using Schronisko.Core.Abstrakcje;
using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;

namespace Schronisko.Core.Serwisy;

/// <summary>UC-02: planowanie i odnotowywanie wizyt medycznych.</summary>
public sealed class WizytaSerwis(IWizytaRepozytorium repo, ISesja sesja, IZegar zegar)
{
    public async Task<IReadOnlyList<Wizyta>> PobierzAsync(int? idZwierzecia = null, CancellationToken ct = default)
    {
        sesja.Wymagaj(Uprawnienie.PrzegladWizyt);
        return await repo.PobierzAsync(idZwierzecia, ct);
    }

    public async Task<int> ZaplanujAsync(NowaWizyta dane, CancellationToken ct = default)
    {
        var uzytkownik = sesja.Wymagaj(Uprawnienie.PlanowanieWizyt);
        new Walidator()
            .Warunek(dane.IdZwierzecia > 0, "Wybierz zwierzę.")
            .Warunek(dane.DataPlanowana >= zegar.Teraz.Date, "Data wizyty nie może być z przeszłości.")
            .RzucJesliBledy();

        return await repo.PlanujAsync(dane with { Zalecenia = Tekst.Normalizuj(dane.Zalecenia) }, uzytkownik.Id, ct);
    }

    public async Task OdnotujOdbycieAsync(int idWizyty, string? diagnoza, string? zalecenia, CancellationToken ct = default)
    {
        var uzytkownik = sesja.Wymagaj(Uprawnienie.PlanowanieWizyt);
        var d = Tekst.Normalizuj(diagnoza);
        var z = Tekst.Normalizuj(zalecenia);
        new Walidator().Wymagany(d, "Diagnoza", 500).RzucJesliBledy();

        var zapisano = await repo.OdnotujOdbycieAsync(idWizyty, zegar.Teraz, d!, z, uzytkownik.Id, ct);
        if (!zapisano)
            throw new KonfliktDanychException("Wizyta nie istnieje albo została już odnotowana.");
    }
}
