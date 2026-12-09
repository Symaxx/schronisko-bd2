using Schronisko.Core.Abstrakcje;
using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;

namespace Schronisko.Core.Serwisy;

/// <summary>Karma, zabawki, środki higieniczne: wprowadzanie, aktualizacja i sprawdzanie stanu.</summary>
public sealed class ZasobSerwis(IZasobRepozytorium repo, ISesja sesja)
{
    private const decimal MaksIlosc = 99_999_999.99m;   // DECIMAL(10,2)

    public async Task<IReadOnlyList<Zasob>> PobierzAsync(FiltrZasobow? filtr = null, CancellationToken ct = default)
    {
        sesja.Wymagaj(Uprawnienie.PrzegladZasobow);
        return await repo.PobierzAsync(filtr ?? new FiltrZasobow(), ct);
    }

    public async Task<int> DodajAsync(DaneZasobu dane, CancellationToken ct = default)
    {
        var uzytkownik = sesja.Wymagaj(Uprawnienie.ZarzadzanieZasobami);
        var d = Normalizuj(dane);
        Waliduj(d);
        return await repo.DodajAsync(d, uzytkownik.Id, ct);
    }

    public async Task ZmienAsync(int id, DaneZasobu dane, CancellationToken ct = default)
    {
        var uzytkownik = sesja.Wymagaj(Uprawnienie.ZarzadzanieZasobami);
        var d = Normalizuj(dane);
        Waliduj(d);
        await repo.ZmienAsync(id, d, uzytkownik.Id, ct);
    }

    private static DaneZasobu Normalizuj(DaneZasobu d) =>
        d with { Nazwa = d.Nazwa?.Trim() ?? string.Empty, Jednostka = d.Jednostka?.Trim() ?? string.Empty };

    private static void Waliduj(DaneZasobu d) => new Walidator()
        .Wymagany(d.Nazwa, "Nazwa", 150)
        .Wymagany(d.Jednostka, "Jednostka", 20)
        .Warunek(Enum.IsDefined(d.Kategoria), "Nieprawidłowa kategoria.")
        .Warunek(d.Ilosc >= 0, "Ilość nie może być ujemna.")
        .Warunek(d.Ilosc <= MaksIlosc, "Ilość jest zbyt duża.")
        .Warunek(decimal.Round(d.Ilosc, 2) == d.Ilosc, "Ilość może mieć najwyżej dwa miejsca po przecinku.")
        .RzucJesliBledy();
}
