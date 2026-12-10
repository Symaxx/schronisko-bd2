using Schronisko.App.Dialogi;
using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;

namespace Schronisko.App.Widoki;

internal sealed class WizytyView : WidokBazowy
{
    private readonly WizytaSerwis _wizyty;
    private readonly ZwierzeSerwis _zwierzeta;
    private readonly DataGridView _siatka = UiPomocnik.NowaSiatka();

    public WizytyView(WizytaSerwis wizyty, ZwierzeSerwis zwierzeta, ISesja sesja)
    {
        _wizyty = wizyty;
        _zwierzeta = zwierzeta;

        var odswiez = UiPomocnik.Przycisk("Odśwież");
        var planuj = UiPomocnik.Przycisk("Zaplanuj wizytę");
        var odnotuj = UiPomocnik.Przycisk("Zapisz wynik wizyty");
        planuj.Enabled = odnotuj.Enabled = sesja.Ma(Uprawnienie.PlanowanieWizyt);

        _siatka.Columns.AddRange(
            UiPomocnik.Kolumna("Zwierzę", nameof(Wizyta.ImieZwierzecia), waga: 70),
            UiPomocnik.Kolumna("Planowana", nameof(Wizyta.DataPlanowana), "yyyy-MM-dd HH:mm", 80),
            UiPomocnik.Kolumna("Odbyta", nameof(Wizyta.DataOdbycia), "yyyy-MM-dd HH:mm", 80),
            UiPomocnik.Kolumna("Diagnoza", nameof(Wizyta.Diagnoza), waga: 120),
            UiPomocnik.Kolumna("Zalecenia", nameof(Wizyta.Zalecenia), waga: 140));

        odswiez.Click += async (_, _) => await OdswiezAsync();
        planuj.Click += async (_, _) => await UiPomocnik.BezpieczniePoAsync(this, () => PlanujAsync(null));
        odnotuj.Click += async (_, _) => await UiPomocnik.BezpieczniePoAsync(this, OdnotujAsync);

        Controls.Add(UiPomocnik.Uklad(UiPomocnik.Pasek(odswiez, planuj, odnotuj), _siatka));
    }

    public override Task OdswiezAsync() => UiPomocnik.BezpieczniePoAsync(this, async () =>
        _siatka.DataSource = (await _wizyty.PobierzAsync()).ToList());

    private async Task PlanujAsync(int? idZwierzecia)
    {
        var zwierzeta = await _zwierzeta.PobierzAsync();
        using var dialog = new WizytaPlanDialog(_wizyty, zwierzeta, idZwierzecia);
        if (dialog.ShowDialog(this) == DialogResult.OK) await OdswiezAsync();
    }

    // PU02: zapis wyniku wizyty; w razie potrzeby od razu planowana jest wizyta kontrolna (punkt rozszerzenia).
    private async Task OdnotujAsync()
    {
        if (_siatka.Zaznaczony<Wizyta>() is not { } wizyta) return;
        if (wizyta.Odbyta)
        {
            MessageBox.Show(this, "Wynik tej wizyty został już zapisany.", UiPomocnik.Tytul);
            return;
        }

        using (var dialog = new WizytaOdbycieDialog(_wizyty, wizyta))
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
        }
        await OdswiezAsync();

        if (UiPomocnik.Potwierdz(this, "Zapisano wynik wizyty.\nCzy zaplanować wizytę kontrolną lub dalsze leczenie?"))
            await PlanujAsync(wizyta.IdZwierzecia);
    }
}
