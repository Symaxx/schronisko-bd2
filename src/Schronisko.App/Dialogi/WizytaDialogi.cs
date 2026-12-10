using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;

namespace Schronisko.App.Dialogi;

internal sealed class WizytaPlanDialog : DialogBazowy
{
    private readonly WizytaSerwis _serwis;
    private readonly ComboBox _zwierze;
    private readonly DateTimePicker _data;
    private readonly TextBox _zalecenia;

    /// <param name="wybraneZwierzeId">Wstępnie wybrane zwierzę (np. przy wizycie kontrolnej po PU02).</param>
    public WizytaPlanDialog(WizytaSerwis serwis, IReadOnlyList<Zwierze> zwierzeta, int? wybraneZwierzeId = null)
        : base("Planowanie wizyty medycznej")
    {
        _serwis = serwis;
        _zwierze = Pole("Zwierzę", Lista());
        _zwierze.DisplayMember = nameof(Zwierze.Opis);
        _zwierze.DataSource = zwierzeta.ToList();
        if (wybraneZwierzeId is { } id && zwierzeta.FirstOrDefault(z => z.Id == id) is { } wybrane)
            _zwierze.SelectedItem = wybrane;

        _data = Pole("Termin", new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm",
            Value = DateTime.Today.AddDays(1).AddHours(9)
        });
        _zalecenia = Pole("Powód / zalecenia", TekstWielowierszowy());
    }

    protected override async Task ZapiszAsync()
    {
        var zwierze = _zwierze.SelectedItem as Zwierze;
        await _serwis.ZaplanujAsync(new NowaWizyta(zwierze?.Id ?? 0, _data.Value, _zalecenia.Text));
    }
}

/// <summary>PU02: zapisanie wyniku wizyty w karcie zwierzęcia.</summary>
internal sealed class WizytaOdbycieDialog : DialogBazowy
{
    private readonly WizytaSerwis _serwis;
    private readonly Wizyta _wizyta;
    private readonly TextBox _diagnoza;
    private readonly TextBox _zalecenia;

    public WizytaOdbycieDialog(WizytaSerwis serwis, Wizyta wizyta) : base($"Wynik wizyty – {wizyta.ImieZwierzecia}")
    {
        _serwis = serwis;
        _wizyta = wizyta;
        _diagnoza = Pole("Diagnoza i zabiegi", TekstWielowierszowy(90));
        _zalecenia = Pole("Leki i zalecenia", TekstWielowierszowy(90));
        _zalecenia.Text = wizyta.Zalecenia;
    }

    protected override Task ZapiszAsync() =>
        _serwis.OdnotujOdbycieAsync(_wizyta.Id, _diagnoza.Text, _zalecenia.Text);
}
