using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;
using Schronisko.Core.Tests.Pomocnicze;

namespace Schronisko.Core.Tests;

public class PolitykaUprawnienTests
{
    // Macierz ról zgodna z opisem świata (N08): kierownik – osoby, pracownik – zwierzęta/wizyty/zasoby/harmonogram,
    // wolontariusz – tylko własne wpisy o czynnościach.
    [Theory]
    [InlineData(Rola.Kierownik, Uprawnienie.ZarzadzanieOsobami, true)]
    [InlineData(Rola.Kierownik, Uprawnienie.PrzegladZwierzat, true)]
    [InlineData(Rola.Kierownik, Uprawnienie.PrzegladZasobow, true)]
    [InlineData(Rola.Kierownik, Uprawnienie.EdycjaZwierzat, false)]
    [InlineData(Rola.Kierownik, Uprawnienie.PlanowanieWizyt, false)]
    [InlineData(Rola.Kierownik, Uprawnienie.ZarzadzanieZasobami, false)]
    [InlineData(Rola.Kierownik, Uprawnienie.WykonywanieZadan, false)]
    [InlineData(Rola.Pracownik, Uprawnienie.EdycjaZwierzat, true)]
    [InlineData(Rola.Pracownik, Uprawnienie.PlanowanieWizyt, true)]
    [InlineData(Rola.Pracownik, Uprawnienie.PrzypisywanieZadan, true)]
    [InlineData(Rola.Pracownik, Uprawnienie.ZarzadzanieZasobami, true)]
    [InlineData(Rola.Pracownik, Uprawnienie.ZarzadzanieOsobami, false)]
    [InlineData(Rola.Pracownik, Uprawnienie.WykonywanieZadan, false)]
    [InlineData(Rola.Wolontariusz, Uprawnienie.PrzegladZwierzat, true)]
    [InlineData(Rola.Wolontariusz, Uprawnienie.WykonywanieZadan, true)]
    [InlineData(Rola.Wolontariusz, Uprawnienie.EdycjaZwierzat, false)]
    [InlineData(Rola.Wolontariusz, Uprawnienie.PrzegladWizyt, false)]
    [InlineData(Rola.Wolontariusz, Uprawnienie.PrzegladZasobow, false)]
    [InlineData(Rola.Wolontariusz, Uprawnienie.PrzegladWszystkichZadan, false)]
    [InlineData(Rola.Wolontariusz, Uprawnienie.PrzypisywanieZadan, false)]
    [InlineData(Rola.Wolontariusz, Uprawnienie.ZarzadzanieOsobami, false)]
    public void Ma_ZwracaOczekiwanaDecyzje(Rola rola, Uprawnienie uprawnienie, bool oczekiwane) =>
        Assert.Equal(oczekiwane, PolitykaUprawnien.Ma(rola, uprawnienie));

    [Fact]
    public void KazdeUprawnienieMaPrzynajmniejJednaRole() =>
        Assert.All(Enum.GetValues<Uprawnienie>(), u =>
            Assert.Contains(Enum.GetValues<Rola>(), r => PolitykaUprawnien.Ma(r, u)));
}

public class SesjaTests
{
    [Fact]
    public void Wymagaj_BezLogowania_RzucaBrakUprawnien() =>
        Assert.Throws<BrakUprawnienException>(() => new Sesja().Wymagaj(Uprawnienie.PrzegladZwierzat));

    [Fact]
    public void Wymagaj_ZbytNiskaRola_RzucaBrakUprawnien()
    {
        var sesja = Uzytkownicy.ZalogowanaSesja(Uzytkownicy.Wolontariusz);
        Assert.Throws<BrakUprawnienException>(() => sesja.Wymagaj(Uprawnienie.EdycjaZwierzat));
    }

    [Fact]
    public void Wymagaj_PoprawnaRola_ZwracaUzytkownika()
    {
        var sesja = Uzytkownicy.ZalogowanaSesja(Uzytkownicy.Pracownik);
        Assert.Same(Uzytkownicy.Pracownik, sesja.Wymagaj(Uprawnienie.EdycjaZwierzat));
    }

    [Fact]
    public void Wyloguj_CzyscUzytkownika()
    {
        var sesja = Uzytkownicy.ZalogowanaSesja(Uzytkownicy.Kierownik);
        sesja.Wyloguj();
        Assert.Null(sesja.Biezacy);
        Assert.False(sesja.Ma(Uprawnienie.PrzegladZwierzat));
    }
}

public class Sha256HaszerKoduTests
{
    private readonly Sha256HaszerKodu _haszer = new();

    [Fact]
    public void Zahaszuj_ZnanyWektorTestowy() =>
        Assert.Equal("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", _haszer.Zahaszuj("abc"));

    [Fact]
    public void Zahaszuj_IgnorujeBialeZnakiNaKrancach() =>
        Assert.Equal(_haszer.Zahaszuj("KARTA001"), _haszer.Zahaszuj("  KARTA001\n"));

    [Fact]
    public void Zahaszuj_RozrozniaWielkoscLiter() =>
        Assert.NotEqual(_haszer.Zahaszuj("KARTA001"), _haszer.Zahaszuj("karta001"));
}
