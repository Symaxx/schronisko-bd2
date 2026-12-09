using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;
using Schronisko.Core.Tests.Pomocnicze;

namespace Schronisko.Core.Tests;

public class UwierzytelnianieSerwisTests
{
    private readonly FakeOsobaRepo _osoby = new();
    private readonly FakeZegar _zegar = new();
    private readonly Sha256HaszerKodu _haszer = new();
    private readonly Sesja _sesja = new();
    private readonly UwierzytelnianieSerwis _serwis;

    public UwierzytelnianieSerwisTests()
    {
        _osoby.PoHashu[_haszer.Zahaszuj("KARTA001")] = Uzytkownicy.Kierownik;
        _serwis = new UwierzytelnianieSerwis(_osoby, _haszer, _sesja, _zegar);
    }

    [Fact]
    public async Task Zaloguj_PoprawnyKod_UstawiaSesje()
    {
        var u = await _serwis.ZalogujAsync("KARTA001");

        Assert.Equal(Uzytkownicy.Kierownik, u);
        Assert.Equal(Uzytkownicy.Kierownik, _sesja.Biezacy);
    }

    [Fact]
    public async Task Zaloguj_DoRepozytoriumTrafiaTylkoHash_NigdyJawnyKod()
    {
        await _serwis.ZalogujAsync("KARTA001");

        var przekazane = Assert.Single(_osoby.ZapytaneHasze);
        Assert.NotEqual("KARTA001", przekazane);
        Assert.Equal(_haszer.Zahaszuj("KARTA001"), przekazane);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Zaloguj_PustyKod_RzucaWalidacje_BezZapytaniaDoBazy(string? kod)
    {
        await Assert.ThrowsAsync<WalidacjaException>(() => _serwis.ZalogujAsync(kod));
        Assert.Empty(_osoby.ZapytaneHasze);
    }

    [Fact]
    public async Task Zaloguj_BlednyKod_RzucaWyjatek_ISesjaPozostajePusta()
    {
        await Assert.ThrowsAsync<NieudaneLogowanieException>(() => _serwis.ZalogujAsync("ZLY"));
        Assert.Null(_sesja.Biezacy);
    }

    [Fact]
    public async Task Zaloguj_PoPiecioruBledach_BlokujeNawetPoprawnyKod()
    {
        for (var i = 0; i < UwierzytelnianieSerwis.MaksymalnaLiczbaProb; i++)
            await Assert.ThrowsAsync<NieudaneLogowanieException>(() => _serwis.ZalogujAsync("ZLY"));

        var ex = await Assert.ThrowsAsync<NieudaneLogowanieException>(() => _serwis.ZalogujAsync("KARTA001"));
        Assert.Contains("Zbyt wiele", ex.Message);
        Assert.Null(_sesja.Biezacy);
    }

    [Fact]
    public async Task Zaloguj_PoUplywieBlokady_ZnowuDziala()
    {
        for (var i = 0; i < UwierzytelnianieSerwis.MaksymalnaLiczbaProb; i++)
            await Assert.ThrowsAsync<NieudaneLogowanieException>(() => _serwis.ZalogujAsync("ZLY"));

        _zegar.Teraz += UwierzytelnianieSerwis.CzasBlokady + TimeSpan.FromSeconds(1);

        Assert.Equal(Uzytkownicy.Kierownik, await _serwis.ZalogujAsync("KARTA001"));
    }

    [Fact]
    public async Task Zaloguj_UdaneLogowanieZerujeLicznikBledow()
    {
        for (var i = 0; i < UwierzytelnianieSerwis.MaksymalnaLiczbaProb - 1; i++)
            await Assert.ThrowsAsync<NieudaneLogowanieException>(() => _serwis.ZalogujAsync("ZLY"));
        await _serwis.ZalogujAsync("KARTA001");
        _serwis.Wyloguj();

        // po sukcesie kolejne błędy liczone są od zera – jedna pomyłka nie blokuje
        await Assert.ThrowsAsync<NieudaneLogowanieException>(() => _serwis.ZalogujAsync("ZLY"));
        Assert.Equal(Uzytkownicy.Kierownik, await _serwis.ZalogujAsync("KARTA001"));
    }
}
