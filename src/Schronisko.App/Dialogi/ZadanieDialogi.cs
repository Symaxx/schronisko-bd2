using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;

namespace Schronisko.App.Dialogi;

internal sealed class ZadanieZlecDialog : DialogBazowy
{
    private sealed record Wybor(int? Id, string Nazwa);

    private readonly ZadanieSerwis _serwis;
    private readonly ComboBox _zwierze;
    private readonly ComboBox _wolontariusz;
    private readonly ComboBox _typ;
    private readonly DateTimePicker _termin;
    private readonly TextBox _notatka;

    public ZadanieZlecDialog(ZadanieSerwis serwis, IReadOnlyList<Zwierze> zwierzeta, IReadOnlyList<OsobaInfo> wolontariusze)
        : base("Nowe zadanie")
    {
        _serwis = serwis;
        _zwierze = Pole("Zwierzę", Lista());
        _zwierze.DisplayMember = nameof(Zwierze.Opis);
        _zwierze.DataSource = zwierzeta.ToList();

        _typ = Pole("Typ zadania", Lista());
        _typ.DataSource = Enum.GetValues<TypZadania>();

        _wolontariusz = Pole("Wolontariusz", Lista());
        _wolontariusz.DisplayMember = nameof(Wybor.Nazwa);
        _wolontariusz.DataSource = new[] { new Wybor(null, "(nieprzypisane)") }
            .Concat(wolontariusze.Select(w => new Wybor(w.Id, w.PelneNazwisko))).ToList();

        _termin = Pole("Termin", new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm",
            Value = DateTime.Now.Date.AddHours(DateTime.Now.Hour + 1)
        });
        _notatka = Pole("Notatka", TekstWielowierszowy(60));
    }

    protected override async Task ZapiszAsync()
    {
        var zwierze = _zwierze.SelectedItem as Zwierze;
        var wolontariusz = (Wybor)_wolontariusz.SelectedItem!;
        await _serwis.ZlecAsync(new NoweZadanie(
            zwierze?.Id ?? 0, wolontariusz.Id, (TypZadania)_typ.SelectedItem!, _termin.Value, _notatka.Text));
    }
}

/// <summary>PU01: wolontariusz potwierdza wykonanie czynności i opcjonalnie dodaje uwagi.</summary>
internal sealed class ZadanieWykonajDialog : DialogBazowy
{
    private readonly ZadanieSerwis _serwis;
    private readonly Zadanie _zadanie;
    private readonly TextBox _notatka;

    public ZadanieWykonajDialog(ZadanieSerwis serwis, Zadanie zadanie)
        : base($"Wykonanie zadania – {zadanie.Typ}, {zadanie.ImieZwierzecia}", 500)
    {
        _serwis = serwis;
        _zadanie = zadanie;
        Pole("Zadanie", new Label
        {
            Text = $"{zadanie.Typ}: {zadanie.ImieZwierzecia}, termin {zadanie.TerminPlanowany:yyyy-MM-dd HH:mm}",
            AutoSize = true, Margin = new Padding(3, 9, 3, 3)
        });
        _notatka = Pole("Uwagi", TekstWielowierszowy(70));
        _notatka.Text = zadanie.Notatka;
    }

    protected override Task ZapiszAsync() => _serwis.WykonajAsync(_zadanie.Id, _notatka.Text);
}
