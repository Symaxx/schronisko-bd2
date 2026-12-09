using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;
using Schronisko.Core.Tests.Pomocnicze;

namespace Schronisko.Core.Tests;

[Trait("Przypadek", "N08")]
public class UprawnieniaTests
{
    // Oczekiwana macierz zapisana niezależnie od implementacji – to jest „specyfikacja” z opisu świata.
    [Fact]
    public void PolitykaUprawnien_ZgodnaZMacierzaRol()
    {
        var oczekiwane = new Dictionary<Rola, Uprawnienie[]>
        {
            [Rola.Kierownik] =
            [
                Uprawnienie.PrzegladZwierzat, Uprawnienie.PrzegladWizyt,
                Uprawnienie.PrzegladWszystkichZadan, Uprawnienie.PrzegladZasobow, Uprawnienie.ZarzadzanieOsobami
            ],
            [Rola.Pracownik] =
            [
                Uprawnienie.PrzegladZwierzat, Uprawnienie.EdycjaZwierzat, Uprawnienie.PrzegladWizyt,
                Uprawnienie.PlanowanieWizyt, Uprawnienie.PrzegladWszystkichZadan, Uprawnienie.PrzypisywanieZadan,
                Uprawnienie.PrzegladZasobow, Uprawnienie.ZarzadzanieZasobami
            ],
            [Rola.Wolontariusz] = [Uprawnienie.PrzegladZwierzat, Uprawnienie.WykonywanieZadan]
        };

        foreach (var rola in Enum.GetValues<Rola>())
            foreach (var uprawnienie in Enum.GetValues<Uprawnienie>())
                Assert.True(oczekiwane[rola].Contains(uprawnienie) == PolitykaUprawnien.Ma(rola, uprawnienie),
                    $"Niezgodność dla {rola} / {uprawnienie}");
    }

    [Fact]
    public void Sesja_BezLogowania_RzucaBrakUprawnien() =>
        Assert.Throws<BrakUprawnienException>(() => new Sesja().Wymagaj(Uprawnienie.PrzegladZwierzat));

    [Fact]
    public void Sesja_RolaBezUprawnienia_RzucaBrakUprawnien()
    {
        var sesja = Uzytkownicy.ZalogowanaSesja(Uzytkownicy.Wolontariusz);
        Assert.Throws<BrakUprawnienException>(() => sesja.Wymagaj(Uprawnienie.EdycjaZwierzat));
    }
}
