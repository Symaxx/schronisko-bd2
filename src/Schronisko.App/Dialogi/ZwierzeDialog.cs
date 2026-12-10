using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;

namespace Schronisko.App.Dialogi;

/// <summary>Przyjęcie nowego zwierzęcia (edytowane == null) albo edycja istniejącego.</summary>
internal sealed class ZwierzeDialog : DialogBazowy
{
    private readonly ZwierzeSerwis _serwis;
    private readonly Zwierze? _edytowane;

    private readonly TextBox _imie;
    private readonly ComboBox _gatunek;
    private readonly TextBox _rasa;
    private readonly DateTimePicker _dataPrzyjecia;
    private readonly TextBox _stan;
    private readonly TextBox _notatki;

    public ZwierzeDialog(ZwierzeSerwis serwis, Zwierze? edytowane = null)
        : base(edytowane is null ? "Przyjęcie zwierzęcia" : "Edycja zwierzęcia")
    {
        _serwis = serwis;
        _edytowane = edytowane;

        _imie = Pole("Imię", new TextBox { MaxLength = 50 });
        _gatunek = Pole("Gatunek", Lista());
        _gatunek.DataSource = Enum.GetValues<Gatunek>();
        _rasa = Pole("Rasa", new TextBox { MaxLength = 50 });
        _dataPrzyjecia = Pole("Data przyjęcia", new DateTimePicker { Format = DateTimePickerFormat.Short });
        _stan = Pole("Stan zdrowia", new TextBox { MaxLength = 100 });
        _notatki = Pole("Notatki opieki", TekstWielowierszowy());

        if (edytowane is not null)
        {
            _imie.Text = edytowane.Imie;
            _gatunek.SelectedItem = edytowane.Gatunek;
            _rasa.Text = edytowane.Rasa;
            _dataPrzyjecia.Value = edytowane.DataPrzyjecia.ToDateTime(TimeOnly.MinValue);
            _stan.Text = edytowane.StanZdrowia;
            _notatki.Text = edytowane.NotatkiOpieki;
        }
    }

    protected override async Task ZapiszAsync()
    {
        var gatunek = (Gatunek)_gatunek.SelectedItem!;
        var przyjecie = DateOnly.FromDateTime(_dataPrzyjecia.Value);

        if (_edytowane is null)
        {
            await _serwis.PrzyjmijAsync(new DaneZwierzecia(
                _imie.Text, gatunek, _rasa.Text, przyjecie, null,
                StatusZwierzecia.WSchronisku, _stan.Text, _notatki.Text));
        }
        else
        {
            // Status i data oddania zmienia się wyłącznie przez „Zarejestruj oddanie”.
            var dane = _edytowane.ToDane() with
            {
                Imie = _imie.Text, Gatunek = gatunek, Rasa = _rasa.Text, DataPrzyjecia = przyjecie,
                StanZdrowia = _stan.Text, NotatkiOpieki = _notatki.Text
            };
            await _serwis.ZmienAsync(_edytowane.Id, dane);
        }
    }
}

internal sealed class OddanieDialog : DialogBazowy
{
    private readonly ZwierzeSerwis _serwis;
    private readonly Zwierze _zwierze;
    private readonly DateTimePicker _data;

    public OddanieDialog(ZwierzeSerwis serwis, Zwierze zwierze) : base($"Oddanie zwierzęcia – {zwierze.Imie}", 460)
    {
        _serwis = serwis;
        _zwierze = zwierze;
        Pole("Zwierzę", new Label { Text = zwierze.Opis, AutoSize = true, Margin = new Padding(3, 9, 3, 3) });
        _data = Pole("Data oddania", new DateTimePicker { Format = DateTimePickerFormat.Short });
    }

    protected override Task ZapiszAsync() =>
        _serwis.ZarejestrujOddanieAsync(_zwierze.Id, DateOnly.FromDateTime(_data.Value));
}
