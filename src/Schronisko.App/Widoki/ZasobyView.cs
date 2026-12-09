using Schronisko.App.Dialogi;
using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;

namespace Schronisko.App.Widoki;

internal sealed class ZasobyView : WidokBazowy
{
    private readonly ZasobSerwis _serwis;
    private readonly ComboBox _kategoria = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _fraza = new() { PlaceholderText = "Nazwa zasobu" };
    private readonly DataGridView _siatka = UiPomocnik.NowaSiatka();

    public ZasobyView(ZasobSerwis serwis, ISesja sesja)
    {
        _serwis = serwis;
        _kategoria.Width = LogicalToDeviceUnits(120);
        _fraza.Width = LogicalToDeviceUnits(180);

        _kategoria.Items.Add("(wszystkie)");
        foreach (var k in Enum.GetValues<KategoriaZasobu>()) _kategoria.Items.Add(k);
        _kategoria.SelectedIndex = 0;

        var szukaj = UiPomocnik.Przycisk("Szukaj");
        var dodaj = UiPomocnik.Przycisk("Dodaj zasób");
        var edytuj = UiPomocnik.Przycisk("Aktualizuj");
        dodaj.Enabled = edytuj.Enabled = sesja.Ma(Uprawnienie.ZarzadzanieZasobami);

        _siatka.Columns.AddRange(
            UiPomocnik.Kolumna("Nazwa", nameof(Zasob.Nazwa), waga: 150),
            UiPomocnik.Kolumna("Kategoria", nameof(Zasob.Kategoria), waga: 60),
            UiPomocnik.Kolumna("Ilość", nameof(Zasob.Ilosc), "N2", 60),
            UiPomocnik.Kolumna("Jednostka", nameof(Zasob.Jednostka), waga: 50));
        _siatka.Columns[2].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

        szukaj.Click += async (_, _) => await OdswiezAsync();
        _fraza.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            await OdswiezAsync();
        };
        dodaj.Click += async (_, _) => await OtworzAsync(null);
        edytuj.Click += async (_, _) =>
        {
            if (_siatka.Zaznaczony<Zasob>() is { } z) await OtworzAsync(z);
        };
        _siatka.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0 && edytuj.Enabled && _siatka.Zaznaczony<Zasob>() is { } z) await OtworzAsync(z);
        };

        var pasek = UiPomocnik.Pasek(UiPomocnik.Etykieta("Kategoria:"), _kategoria, UiPomocnik.Etykieta("Szukaj:"),
            _fraza, szukaj, dodaj, edytuj);
        Controls.Add(UiPomocnik.Uklad(pasek, _siatka));
    }

    public override Task OdswiezAsync() => UiPomocnik.BezpieczniePoAsync(this, async () =>
    {
        var kategoria = _kategoria.SelectedItem is KategoriaZasobu k ? k : (KategoriaZasobu?)null;
        _siatka.DataSource = (await _serwis.PobierzAsync(new FiltrZasobow(kategoria, _fraza.Text))).ToList();
    });

    private async Task OtworzAsync(Zasob? zasob)
    {
        using var dialog = new ZasobDialog(_serwis, zasob);
        if (dialog.ShowDialog(this) == DialogResult.OK) await OdswiezAsync();
    }
}
