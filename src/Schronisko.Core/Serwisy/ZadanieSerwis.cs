using Schronisko.Core.Abstrakcje;
using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;

namespace Schronisko.Core.Serwisy;

/// <summary>PU01: harmonogram karmienia i sprzątania oraz wpisy o wykonanych czynnościach.</summary>
public sealed class ZadanieSerwis(IZadanieRepozytorium repo, ISesja sesja, IZegar zegar)
{
    /// <summary>Wolontariusz widzi wyłącznie własny harmonogram, kierownik i pracownik – wszystkie zadania.</summary>
    public async Task<IReadOnlyList<Zadanie>> PobierzAsync(bool tylkoNiewykonane, CancellationToken ct = default)
    {
        FiltrZadan filtr;
        if (sesja.Ma(Uprawnienie.PrzegladWszystkichZadan))
            filtr = new FiltrZadan(null, tylkoNiewykonane);
        else
            filtr = new FiltrZadan(sesja.Wymagaj(Uprawnienie.WykonywanieZadan).Id, tylkoNiewykonane);

        return await repo.PobierzAsync(filtr, ct);
    }

    public async Task<int> ZlecAsync(NoweZadanie dane, CancellationToken ct = default)
    {
        var uzytkownik = sesja.Wymagaj(Uprawnienie.PrzypisywanieZadan);
        new Walidator()
            .Warunek(dane.IdZwierzecia > 0, "Wybierz zwierzę.")
            .Warunek(Enum.IsDefined(dane.Typ), "Nieprawidłowy typ zadania.")
            .Warunek(dane.TerminPlanowany != default, "Podaj termin zadania.")
            .Opcjonalny(dane.Notatka, "Notatka", 500)
            .RzucJesliBledy();

        return await repo.DodajAsync(dane with { Notatka = Tekst.Normalizuj(dane.Notatka) }, uzytkownik.Id, ct);
    }

    /// <summary>Wolontariusz może odnotować wyłącznie zadanie przypisane do siebie.</summary>
    public async Task WykonajAsync(int idZadania, string? notatka, CancellationToken ct = default)
    {
        var uzytkownik = sesja.Wymagaj(Uprawnienie.WykonywanieZadan);
        new Walidator().Opcjonalny(notatka, "Notatka", 500).RzucJesliBledy();

        var zadanie = await repo.PobierzPoIdAsync(idZadania, ct)
                      ?? throw new NieZnalezionoException("Nie znaleziono zadania.");

        if (zadanie.PrzypisanyWolontariuszId != uzytkownik.Id)
            throw new BrakUprawnienException("Możesz odnotować tylko zadania przypisane do Ciebie.");

        if (zadanie.Wykonane)
            throw new KonfliktDanychException("To zadanie zostało już wykonane.");

        var zapisano = await repo.OznaczJakoWykonaneAsync(
            idZadania, uzytkownik.Id, zegar.Teraz, Tekst.Normalizuj(notatka), ct);
        if (!zapisano)
            throw new KonfliktDanychException("To zadanie zostało już wykonane.");
    }
}
