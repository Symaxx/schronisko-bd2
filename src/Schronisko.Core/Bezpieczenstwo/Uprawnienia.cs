using Schronisko.Core.Domena;

namespace Schronisko.Core.Bezpieczenstwo;

public enum Uprawnienie
{
    PrzegladZwierzat,
    EdycjaZwierzat,          // przyjęcie, edycja, rejestracja oddania
    PrzegladWizyt,
    PlanowanieWizyt,         // planowanie i zapisywanie wyniku wizyty
    PrzegladWszystkichZadan,
    PrzypisywanieZadan,      // planowanie harmonogramu karmienia i sprzątania
    WykonywanieZadan,        // wpisy o wykonanych czynnościach
    PrzegladZasobow,
    ZarzadzanieZasobami,
    ZarzadzanieOsobami       // przyjęcie, edycja, zwolnienie, anonimizacja (RODO)
}

/// <summary>
/// Jedyne miejsce definiujące, co wolno której roli (wymaganie N08 z opisu świata):
/// kierownik – dane pracowników i wolontariuszy; pracownik – zwierzęta, wizyty, harmonogram, zasoby;
/// wolontariusz – tylko wpisy o czynnościach i dane potrzebne do ich wykonania.
/// Kierownik dodatkowo ma wgląd (tylko odczyt) w dane schroniska.
/// </summary>
public static class PolitykaUprawnien
{
    private static readonly IReadOnlyDictionary<Rola, HashSet<Uprawnienie>> Mapa =
        new Dictionary<Rola, HashSet<Uprawnienie>>
        {
            [Rola.Kierownik] =
            [
                Uprawnienie.PrzegladZwierzat, Uprawnienie.PrzegladWizyt,
                Uprawnienie.PrzegladWszystkichZadan, Uprawnienie.PrzegladZasobow,
                Uprawnienie.ZarzadzanieOsobami
            ],
            [Rola.Pracownik] =
            [
                Uprawnienie.PrzegladZwierzat, Uprawnienie.EdycjaZwierzat,
                Uprawnienie.PrzegladWizyt, Uprawnienie.PlanowanieWizyt,
                Uprawnienie.PrzegladWszystkichZadan, Uprawnienie.PrzypisywanieZadan,
                Uprawnienie.PrzegladZasobow, Uprawnienie.ZarzadzanieZasobami
            ],
            [Rola.Wolontariusz] = [Uprawnienie.PrzegladZwierzat, Uprawnienie.WykonywanieZadan]
        };

    public static bool Ma(Rola rola, Uprawnienie uprawnienie) => Mapa[rola].Contains(uprawnienie);
}
