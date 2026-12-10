using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;

namespace Schronisko.App.Dialogi;

/// <summary>PU03: przyjęcie pracownika / wolontariusza (edytowana == null) albo edycja jego danych.</summary>
internal sealed class OsobaDialog : DialogBazowy
{
    private readonly OsobySerwis _serwis;
    private readonly OsobaInfo? _edytowana;
    private readonly TextBox _imie;
    private readonly TextBox _nazwisko;
    private readonly ComboBox _rola;
    private readonly TextBox _kontakt;
    private readonly TextBox? _kod;

    public OsobaDialog(OsobySerwis serwis, OsobaInfo? edytowana = null)
        : base(edytowana is null ? "Przyjęcie pracownika / wolontariusza" : "Edycja danych osoby")
    {
        _serwis = serwis;
        _edytowana = edytowana;

        _imie = Pole("Imię", new TextBox { MaxLength = 100 });
        _nazwisko = Pole("Nazwisko", new TextBox { MaxLength = 100 });
        _rola = Pole("Rola", Lista());
        _rola.DataSource = new[] { Rola.Pracownik, Rola.Wolontariusz };
        _kontakt = Pole("Kontakt", new TextBox { MaxLength = 200 });

        if (edytowana is null)
            _kod = Pole("Kod karty (do logowania)", new TextBox { MaxLength = OsobySerwis.MaksDlugoscKodu, UseSystemPasswordChar = true });
        else
        {
            _imie.Text = edytowana.Imie;
            _nazwisko.Text = edytowana.Nazwisko;
            _rola.SelectedItem = edytowana.Rola;
            _kontakt.Text = edytowana.Kontakt;
        }
    }

    protected override async Task ZapiszAsync()
    {
        var dane = new DaneOsoby(_imie.Text, _nazwisko.Text, (Rola)_rola.SelectedItem!, _kontakt.Text);
        if (_edytowana is null) await _serwis.PrzyjmijAsync(dane, _kod!.Text);
        else await _serwis.ZmienAsync(_edytowana.Id, dane);
    }
}