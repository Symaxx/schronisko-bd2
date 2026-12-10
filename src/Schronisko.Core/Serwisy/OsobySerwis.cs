using Schronisko.Core.Abstrakcje;
using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;

namespace Schronisko.Core.Serwisy;

/// <summary>
/// PU03 i zarządzanie kontami: przyjęcie, edycja, zwolnienie oraz anonimizacja (RODO).
/// Numer karty trafia do bazy wyłącznie jako hasz (wymaganie N10), a dane kontaktowe widzi tylko kierownik (N09).
/// </summary>
public sealed class OsobySerwis(IOsobaRepozytorium repo, IHaszerKodu haszer, ISesja sesja)
{
    public const int MinDlugoscKodu = 6;
    public const int MaksDlugoscKodu = 64;

    // Kierownik jest w schronisku jeden – nie można przyjąć ani przekwalifikować kolejnego.
    private static readonly Rola[] RoleDoNadania = [Rola.Pracownik, Rola.Wolontariusz];

    /// <summary>Lista wolontariuszy do przypisywania zadań – bez danych kontaktowych.</summary>
    public async Task<IReadOnlyList<OsobaInfo>> PobierzWolontariuszyAsync(CancellationToken ct = default)
    {
        sesja.Wymagaj(Uprawnienie.PrzypisywanieZadan);
        return await repo.PobierzAktywnychWolontariuszyAsync(ct);
    }

    public async Task<IReadOnlyList<OsobaInfo>> PobierzWszystkieAsync(CancellationToken ct = default)
    {
        sesja.Wymagaj(Uprawnienie.ZarzadzanieOsobami);
        return await repo.PobierzWszystkieAsync(ct);
    }

    public async Task<int> PrzyjmijAsync(DaneOsoby dane, string? kodKarty, CancellationToken ct = default)
    {
        var uzytkownik = sesja.Wymagaj(Uprawnienie.ZarzadzanieOsobami);
        var d = Normalizuj(dane);
        var kod = kodKarty?.Trim();

        Waliduj(d)
            .Warunek(!string.IsNullOrEmpty(kod) && kod.Length is >= MinDlugoscKodu and <= MaksDlugoscKodu,
                $"Numer karty musi mieć od {MinDlugoscKodu} do {MaksDlugoscKodu} znaków.")
            .RzucJesliBledy();

        return await repo.DodajAsync(d, haszer.Zahaszuj(kod!), uzytkownik.Id, ct);
    }

    public async Task ZmienAsync(int id, DaneOsoby dane, CancellationToken ct = default)
    {
        var uzytkownik = sesja.Wymagaj(Uprawnienie.ZarzadzanieOsobami);
        var d = Normalizuj(dane);
        Waliduj(d).RzucJesliBledy();
        await repo.ZmienAsync(id, d, uzytkownik.Id, ct);
    }

    /// <summary>Zwolnienie (aktywna = false) lub ponowne zatrudnienie (aktywna = true).</summary>
    public async Task UstawAktywnoscAsync(int id, bool aktywna, CancellationToken ct = default)
    {
        var uzytkownik = sesja.Wymagaj(Uprawnienie.ZarzadzanieOsobami);
        if (id == uzytkownik.Id)
            throw new WalidacjaException("Nie można zmienić statusu własnego konta.");

        await repo.UstawAktywnoscAsync(id, aktywna, uzytkownik.Id, ct);
    }

    public async Task AnonimizujAsync(int id, CancellationToken ct = default)
    {
        var uzytkownik = sesja.Wymagaj(Uprawnienie.ZarzadzanieOsobami);
        if (id == uzytkownik.Id)
            throw new WalidacjaException("Nie można zanonimizować własnego konta.");

        await repo.AnonimizujAsync(id, uzytkownik.Id, ct);
    }

    private static DaneOsoby Normalizuj(DaneOsoby d) => d with
    {
        Imie = d.Imie?.Trim() ?? string.Empty,
        Nazwisko = d.Nazwisko?.Trim() ?? string.Empty,
        Kontakt = Tekst.Normalizuj(d.Kontakt)
    };

    private static Walidator Waliduj(DaneOsoby d) => new Walidator()
        .Wymagany(d.Imie, "Imię", 100)
        .Wymagany(d.Nazwisko, "Nazwisko", 100)
        .Opcjonalny(d.Kontakt, "Kontakt", 200)
        .Warunek(RoleDoNadania.Contains(d.Rola), "Rola musi być równa „Pracownik” albo „Wolontariusz”.");
}
