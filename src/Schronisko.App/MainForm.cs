using Microsoft.Extensions.DependencyInjection;
using Schronisko.App.Widoki;
using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;

namespace Schronisko.App;

internal sealed class MainForm : Form
{
    private readonly TabControl _zakladki = new() { Dock = DockStyle.Fill };

    /// <summary>true = użytkownik kliknął „Wyloguj” (pokaż ekran logowania), false = zamknął okno.</summary>
    public bool WylogowanoPrzyciskiem { get; private set; }

    public MainForm(ISesja sesja, IServiceProvider uslugi)
    {
        var uzytkownik = sesja.Biezacy ?? throw new InvalidOperationException("Brak zalogowanego użytkownika.");

        Text = "Schronisko dla zwierząt";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(LogicalToDeviceUnits(1000), LogicalToDeviceUnits(520));
        ClientSize = new Size(LogicalToDeviceUnits(1200), LogicalToDeviceUnits(680));

        var kto = new Label
        {
            Text = $"Zalogowano: {uzytkownik.PelneNazwisko} ({uzytkownik.Rola})",
            AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(8)
        };
        var wyloguj = UiPomocnik.Przycisk("Wyloguj");
        wyloguj.Anchor = AnchorStyles.Right;
        wyloguj.Click += (_, _) => { WylogowanoPrzyciskiem = true; Close(); };

        var gora = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true };
        gora.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        gora.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        gora.Controls.Add(kto, 0, 0);
        gora.Controls.Add(wyloguj, 1, 0);

        // Zakładki powstają wyłącznie dla uprawnień zalogowanej roli (widoki tworzone dopiero wtedy).
        Dodaj(sesja.Ma(Uprawnienie.PrzegladZwierzat), "Zwierzęta", () => uslugi.GetRequiredService<ZwierzetaView>());
        Dodaj(sesja.Ma(Uprawnienie.PrzegladWizyt), "Wizyty medyczne", () => uslugi.GetRequiredService<WizytyView>());
        Dodaj(sesja.Ma(Uprawnienie.PrzegladWszystkichZadan) || sesja.Ma(Uprawnienie.WykonywanieZadan),
            "Zadania", () => uslugi.GetRequiredService<ZadaniaView>());
        Dodaj(sesja.Ma(Uprawnienie.PrzegladZasobow), "Zasoby", () => uslugi.GetRequiredService<ZasobyView>());
        Dodaj(sesja.Ma(Uprawnienie.ZarzadzanieOsobami), "Osoby", () => uslugi.GetRequiredService<OsobyView>());

        // Pierwsza zakładka zależy od roli: terminal wolontariusza od razu pokazuje jego zadania.
        var pierwsza = uzytkownik.Rola switch
        {
            Rola.Wolontariusz => "Zadania",
            Rola.Kierownik => "Osoby",
            _ => "Zwierzęta"
        };
        if (_zakladki.TabPages.Cast<TabPage>().FirstOrDefault(t => t.Text == pierwsza) is { } strona)
            _zakladki.SelectedTab = strona;

        Controls.Add(UiPomocnik.Uklad(gora, _zakladki));

        _zakladki.SelectedIndexChanged += async (_, _) => await OdswiezBiezacaAsync();
        Shown += async (_, _) => await OdswiezBiezacaAsync();
    }

    private void Dodaj(bool dostepna, string tytul, Func<WidokBazowy> utworzWidok)
    {
        if (!dostepna) return;
        var widok = utworzWidok();
        widok.Dock = DockStyle.Fill;
        var strona = new TabPage(tytul) { Tag = widok };
        strona.Controls.Add(widok);
        _zakladki.TabPages.Add(strona);
    }

    // Dane zakładki są wczytywane przy każdym wejściu na nią, więc zawsze są aktualne.
    private async Task OdswiezBiezacaAsync()
    {
        if (_zakladki.SelectedTab?.Tag is WidokBazowy widok)
            await widok.OdswiezAsync();
    }
}
