using Schronisko.Core.Domena;

namespace Schronisko.App.Dialogi;

/// <summary>
/// Szablon okna: kolumna pól + przyciski Zapisz/Anuluj. Zapis wykonuje klasa pochodna (ZapiszAsync);
/// przy błędzie biznesowym okno zostaje otwarte, więc użytkownik nie traci wpisanych danych.
/// Szerokość okna jest stała (skalowana do DPI), a wysokość dopasowuje się do liczby pól.
/// </summary>
internal abstract class DialogBazowy : Form
{
    private readonly TableLayoutPanel _uklad = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
    private readonly TableLayoutPanel _pola = new()
    {
        Dock = DockStyle.Fill,
        ColumnCount = 2,
        Padding = new Padding(12, 12, 12, 4)
    };
    private readonly FlowLayoutPanel _przyciski = new()
    {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.RightToLeft,
        AutoSize = true,
        Padding = new Padding(8)
    };
    private readonly Button _zapisz = new() { Text = "Zapisz", AutoSize = true, MinimumSize = new Size(90, 30) };
    private readonly Button _anuluj = new() { Text = "Anuluj", AutoSize = true, MinimumSize = new Size(90, 30), DialogResult = DialogResult.Cancel };

    private int _wysokoscPol;   // suma wysokości dodanych wierszy (liczona w Pole)

    protected DialogBazowy(string tytul, int szerokosc = 560)
    {
        Text = tytul;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(LogicalToDeviceUnits(szerokosc), LogicalToDeviceUnits(300));

        _pola.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _pola.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _uklad.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _uklad.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _uklad.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _uklad.Controls.Add(_pola, 0, 0);
        _uklad.Controls.Add(_przyciski, 0, 1);

        _przyciski.Controls.Add(_anuluj);
        _przyciski.Controls.Add(_zapisz);
        Controls.Add(_uklad);

        AcceptButton = _zapisz;
        CancelButton = _anuluj;
        _zapisz.Click += async (_, _) => await ZapiszIZamknijAsync();
    }

    protected abstract Task ZapiszAsync();

    /// <summary>Dodaje wiersz „etykieta + kontrolka”. Zwraca kontrolkę, żeby można ją zapamiętać w polu.</summary>
    protected T Pole<T>(string etykieta, T kontrolka) where T : Control
    {
        var wiersz = _pola.RowStyles.Count;
        _pola.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        if (kontrolka is DateTimePicker or NumericUpDown)
        {
            kontrolka.Anchor = AnchorStyles.Left;
            kontrolka.Width = LogicalToDeviceUnits(220);
        }
        else
        {
            kontrolka.Dock = DockStyle.Fill;
        }
        kontrolka.Margin = new Padding(3, 4, 3, 4);

        var napis = new Label { Text = etykieta, AutoSize = true, Margin = new Padding(3, 9, 14, 3) };
        _pola.Controls.Add(napis, 0, wiersz);
        _pola.Controls.Add(kontrolka, 1, wiersz);

        var wysokoscKontrolki = Math.Max(kontrolka.PreferredSize.Height, kontrolka.MinimumSize.Height) + kontrolka.Margin.Vertical;
        var wysokoscNapisu = napis.PreferredSize.Height + napis.Margin.Vertical;
        _wysokoscPol += Math.Max(wysokoscKontrolki, wysokoscNapisu);
        return kontrolka;
    }

    protected TextBox TekstWielowierszowy(int wysokosc = 70)
    {
        var px = LogicalToDeviceUnits(wysokosc);
        return new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Height = px, MinimumSize = new Size(0, px) };
    }

    protected static ComboBox Lista() => new() { DropDownStyle = ComboBoxStyle.DropDownList };

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var wysokosc = _wysokoscPol + _pola.Padding.Vertical + _przyciski.PreferredSize.Height + LogicalToDeviceUnits(8);
        ClientSize = new Size(ClientSize.Width, wysokosc);
        CenterToParent();
    }

    private async Task ZapiszIZamknijAsync()
    {
        _zapisz.Enabled = false;
        try
        {
            await ZapiszAsync();
            DialogResult = DialogResult.OK;
        }
        catch (SchroniskoException ex)
        {
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Nieoczekiwany błąd: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _zapisz.Enabled = true;
        }
    }
}