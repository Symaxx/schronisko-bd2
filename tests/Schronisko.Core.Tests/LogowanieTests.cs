using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;
using Schronisko.Core.Tests.Pomocnicze;

namespace Schronisko.Core.Tests;

[Trait("Przypadek", "N07")]
public class LogowanieTests
{
    private readonly FakeOsobaRepo _osoby = new();
    private readonly FakeZegar _zegar = new();
    private readonly Sha256HaszerKodu _haszer = new();
    private readonly Sesja _sesja = new();
    private readonly UwierzytelnianieSerwis _serwis;

    public LogowanieTests()
    {
        _osoby.PoHashu[_haszer.Zahaszuj("KARTA001")] = Uzytkownicy.Kierownik;
        _serwis = new UwierzytelnianieSerwis(_osoby, _haszer, _sesja, _zegar);
    }

    [Fact]
    public async Task Zaloguj_PoprawnyKod_UstawiaSesje_ABazaDostajeTylkoHasz()
    {
        var uzytkownik = await _serwis.ZalogujAsync("KARTA001");

        Assert.Equal(Uzytkownicy.Kierownik, uzytkownik);
        Assert.Equal(Uzytkownicy.Kierownik, _sesja.Biezacy);
        Assert.Equal(_haszer.Zahaszuj("KARTA001"), Assert.Single(_osoby.ZapytaneHasze));
    }

    [Fact]
    public async Task Zaloguj_BlednyKod_RzucaWyjatek_ISesjaPozostajePusta()
    {
        await Assert.ThrowsAsync<NieudaneLogowanieException>(() => _serwis.ZalogujAsync("ZLY"));
        Assert.Null(_sesja.Biezacy);
    }

    [Fact]
    public async Task Zaloguj_PustyKod_RzucaWalidacje_BezZapytaniaDoBazy()
    {
        await Assert.ThrowsAsync<WalidacjaException>(() => _serwis.ZalogujAsync("   "));
        Assert.Empty(_osoby.ZapytaneHasze);
    }

    [Fact]
    public async Task Zaloguj_PoPiecioruBledach_BlokujeNawetPoprawnyKod()
    {
        for (var i = 0; i < UwierzytelnianieSerwis.MaksymalnaLiczbaProb; i++)
            await Assert.ThrowsAsync<NieudaneLogowanieException>(() => _serwis.ZalogujAsync("ZLY"));

        await Assert.ThrowsAsync<NieudaneLogowanieException>(() => _serwis.ZalogujAsync("KARTA001"));
        Assert.Null(_sesja.Biezacy);
    }

    [Fact]
    public void Haszer_ZnanyWektorTestowy_SHA256() =>
        Assert.Equal("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", _haszer.Zahaszuj("abc"));
}
