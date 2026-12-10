using Schronisko.Core.Domena;

namespace Schronisko.App;

internal static class UiPomocnik
{
    public const string Tytul = "Schronisko";

    /// <summary>Wykonuje akcję i pokazuje użytkownikowi czytelny komunikat, zamiast wywracać aplikację.</summary>
    public static async Task BezpieczniePoAsync(IWin32Window? wlasciciel, Func<Task> akcja)
    {
        try { await akcja(); }
        catch (Exception ex) { PokazBlad(wlasciciel, ex); }
    }

    public static void PokazBlad(IWin32Window? wlasciciel, Exception ex)
    {
        if (ex is SchroniskoException)
            MessageBox.Show(wlasciciel, ex.Message, Tytul, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        else
            MessageBox.Show(wlasciciel, "Wystąpił nieoczekiwany błąd: " + ex.Message, Tytul,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    public static bool Potwierdz(IWin32Window wlasciciel, string pytanie) =>
        MessageBox.Show(wlasciciel, pytanie, Tytul, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    public static DataGridView NowaSiatka() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        AutoGenerateColumns = false,
        MultiSelect = false,
        RowHeadersVisible = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = SystemColors.Window
    };

    public static DataGridViewTextBoxColumn Kolumna(string naglowek, string wlasciwosc, string? format = null, float waga = 100) =>
        new()
        {
            HeaderText = naglowek,
            DataPropertyName = wlasciwosc,
            FillWeight = waga,
            DefaultCellStyle = { Format = format ?? string.Empty }
        };

    public static DataGridViewCheckBoxColumn KolumnaFlagi(string naglowek, string wlasciwosc, float waga = 50) =>
        new() { HeaderText = naglowek, DataPropertyName = wlasciwosc, FillWeight = waga, ReadOnly = true };

    /// <summary>Układ widoku: pasek akcji u góry + zawartość na całą resztę.</summary>
    public static TableLayoutPanel Uklad(Control gora, Control srodek)
    {
        var uklad = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        uklad.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        uklad.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        gora.Dock = DockStyle.Fill;
        uklad.Controls.Add(gora, 0, 0);
        uklad.Controls.Add(srodek, 0, 1);
        return uklad;
    }

    public static FlowLayoutPanel Pasek(params Control[] kontrolki)
    {
        var pasek = new FlowLayoutPanel { AutoSize = true, Padding = new Padding(6), WrapContents = true };
        pasek.Controls.AddRange(kontrolki);
        return pasek;
    }

    public static Label Etykieta(string tekst) =>
        new() { Text = tekst, AutoSize = true, Margin = new Padding(6, 8, 3, 3) };

    public static Button Przycisk(string tekst) => new() { Text = tekst, AutoSize = true, Margin = new Padding(3, 3, 3, 3) };


    public static T? Zaznaczony<T>(this DataGridView siatka) where T : class => siatka.CurrentRow?.DataBoundItem as T;
}
