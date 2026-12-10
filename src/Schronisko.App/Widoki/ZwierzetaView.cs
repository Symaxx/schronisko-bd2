using Schronisko.App.Dialogi;
using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;

namespace Schronisko.App.Widoki;

internal sealed class ZwierzetaView : WidokBazowy
{
    private readonly ZwierzeSerwis _serwis;
    private readonly ComboBox _gatunek = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _fraza = new() { PlaceholderText = "Imię lub rasa" };
    private readonly DataGridView _siatka = UiPomocnik.NowaSiatka();

    public ZwierzetaView(ZwierzeSerwis serwis, ISesja sesja)
    {
        _serwis = serwis;
        _gatunek.Width = LogicalToDeviceUnits(110);
        _fraza.Width = LogicalToDeviceUnits(180);

        _gatunek.Items.Add("(wszystkie)");
        foreach (var g in Enum.GetValues<Gatunek>()) _gatunek.Items.Add(g);
        _gatunek.SelectedIndex = 0;

        var szukaj = UiPomocnik.Przycisk("Szukaj");
        var przyjmij = UiPomocnik.Przycisk("Przyjmij zwierzę");
        var edytuj = UiPomocnik.Przycisk("Edytuj");
        var oddaj = UiPomocnik.Przycisk("Zarejestruj oddanie");
        przyjmij.Enabled = edytuj.Enabled = oddaj.Enabled = sesja.Ma(Uprawnienie.EdycjaZwierzat);

        _siatka.Columns.AddRange(
            UiPomocnik.Kolumna("Imię", nameof(Zwierze.Imie)),
            UiPomocnik.Kolumna("Gatunek", nameof(Zwierze.Gatunek), waga: 60),
            UiPomocnik.Kolumna("Rasa", nameof(Zwierze.Rasa)),
            UiPomocnik.Kolumna("Przyjęcie", nameof(Zwierze.DataPrzyjecia), "yyyy-MM-dd", 70),
            UiPomocnik.Kolumna("Status", nameof(Zwierze.Status), waga: 80),
            UiPomocnik.Kolumna("Oddanie", nameof(Zwierze.DataOddania), "yyyy-MM-dd", 70),
            UiPomocnik.Kolumna("Stan zdrowia", nameof(Zwierze.StanZdrowia), waga: 120));

        szukaj.Click += async (_, _) => await OdswiezAsync();
        _fraza.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            await OdswiezAsync();
        };
        przyjmij.Click += async (_, _) => await EdytujAsync(null);
        edytuj.Click += async (_, _) => await EdytujAsync(_siatka.Zaznaczony<Zwierze>());
        oddaj.Click += async (_, _) => await OddajAsync();
        _siatka.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0 && edytuj.Enabled) await EdytujAsync(_siatka.Zaznaczony<Zwierze>());
        };

        var pasek = UiPomocnik.Pasek(UiPomocnik.Etykieta("Gatunek:"), _gatunek, UiPomocnik.Etykieta("Szukaj:"),
            _fraza, szukaj, przyjmij, edytuj, oddaj);
        Controls.Add(UiPomocnik.Uklad(pasek, _siatka));
    }

    public override Task OdswiezAsync() => UiPomocnik.BezpieczniePoAsync(this, async () =>
    {
        var gatunek = _gatunek.SelectedItem is Gatunek g ? g : (Gatunek?)null;
        var lista = await _serwis.PobierzAsync(new FiltrZwierzat(gatunek, _fraza.Text));
        _siatka.DataSource = lista.ToList();
    });

    private async Task EdytujAsync(Zwierze? zwierze)
    {
        using var dialog = new ZwierzeDialog(_serwis, zwierze);
        if (dialog.ShowDialog(this) == DialogResult.OK) await OdswiezAsync();
    }

    private async Task OddajAsync()
    {
        if (_siatka.Zaznaczony<Zwierze>() is not { } zwierze) return;
        if (zwierze.Status == StatusZwierzecia.Oddane)
        {
            MessageBox.Show(this, "To zwierzę zostało już oddane.", UiPomocnik.Tytul);
            return;
        }
        using var dialog = new OddanieDialog(_serwis, zwierze);
        if (dialog.ShowDialog(this) == DialogResult.OK) await OdswiezAsync();
    }
}
