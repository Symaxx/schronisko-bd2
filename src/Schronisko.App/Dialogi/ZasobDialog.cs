using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;

namespace Schronisko.App.Dialogi;

internal sealed class ZasobDialog : DialogBazowy
{
    private readonly ZasobSerwis _serwis;
    private readonly Zasob? _edytowany;
    private readonly TextBox _nazwa;
    private readonly ComboBox _kategoria;
    private readonly NumericUpDown _ilosc;
    private readonly TextBox _jednostka;

    public ZasobDialog(ZasobSerwis serwis, Zasob? edytowany = null)
        : base(edytowany is null ? "Nowy zasób" : "Edycja zasobu", 500)
    {
        _serwis = serwis;
        _edytowany = edytowany;

        _nazwa = Pole("Nazwa", new TextBox { MaxLength = 150 });
        _kategoria = Pole("Kategoria", Lista());
        _kategoria.DataSource = Enum.GetValues<KategoriaZasobu>();
        _ilosc = Pole("Ilość", new NumericUpDown
        {
            DecimalPlaces = 2, Minimum = 0, Maximum = 99_999_999.99m, ThousandsSeparator = true
        });
        _jednostka = Pole("Jednostka", new TextBox { MaxLength = 20, Text = "szt." });

        if (edytowany is not null)
        {
            _nazwa.Text = edytowany.Nazwa;
            _kategoria.SelectedItem = edytowany.Kategoria;
            _ilosc.Value = edytowany.Ilosc;
            _jednostka.Text = edytowany.Jednostka;
        }
    }

    protected override async Task ZapiszAsync()
    {
        var dane = new DaneZasobu(_nazwa.Text, (KategoriaZasobu)_kategoria.SelectedItem!, _ilosc.Value, _jednostka.Text);
        if (_edytowany is null) await _serwis.DodajAsync(dane);
        else await _serwis.ZmienAsync(_edytowany.Id, dane);
    }
}
