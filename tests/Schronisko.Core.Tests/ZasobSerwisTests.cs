using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;
using Schronisko.Core.Tests.Pomocnicze;

namespace Schronisko.Core.Tests;

public class ZasobSerwisTests
{
    private readonly FakeZasobRepo _repo = new();

    private ZasobSerwis Serwis(Uzytkownik? u) => new(_repo, Uzytkownicy.ZalogowanaSesja(u));

    private static DaneZasobu Poprawne() => new("Karma sucha dla psów", KategoriaZasobu.Karma, 120.5m, "kg");

    [Fact]
    public async Task Dodaj_Pracownik_ZapisujeZIdAktora()
    {
        var id = await Serwis(Uzytkownicy.Pracownik).DodajAsync(Poprawne() with { Nazwa = "  Piłki  ", Jednostka = " szt. " });

        Assert.Equal(9, id);
        var (dane, aktor) = Assert.Single(_repo.Dodane);
        Assert.Equal("Piłki", dane.Nazwa);
        Assert.Equal("szt.", dane.Jednostka);
        Assert.Equal(Uzytkownicy.Pracownik.Id, aktor);
    }

    [Theory]
    [InlineData(Rola.Kierownik)]       // kierownik ma tylko wgląd
    [InlineData(Rola.Wolontariusz)]
    public async Task Dodaj_RolaBezUprawnien_RzucaBrakUprawnien(Rola rola)
    {
        var u = rola == Rola.Kierownik ? Uzytkownicy.Kierownik : Uzytkownicy.Wolontariusz;
        await Assert.ThrowsAsync<BrakUprawnienException>(() => Serwis(u).DodajAsync(Poprawne()));
        Assert.Empty(_repo.Dodane);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Dodaj_PustaNazwa_RzucaWalidacje(string nazwa) =>
        await Assert.ThrowsAsync<WalidacjaException>(() =>
            Serwis(Uzytkownicy.Pracownik).DodajAsync(Poprawne() with { Nazwa = nazwa }));

    [Fact]
    public async Task Dodaj_PustaJednostka_RzucaWalidacje() =>
        await Assert.ThrowsAsync<WalidacjaException>(() =>
            Serwis(Uzytkownicy.Pracownik).DodajAsync(Poprawne() with { Jednostka = " " }));

    [Fact]
    public async Task Dodaj_UjemnaIlosc_RzucaWalidacje() =>
        await Assert.ThrowsAsync<WalidacjaException>(() =>
            Serwis(Uzytkownicy.Pracownik).DodajAsync(Poprawne() with { Ilosc = -1m }));

    [Fact]
    public async Task Dodaj_TrzyMiejscaPoPrzecinku_RzucaWalidacje() =>
        await Assert.ThrowsAsync<WalidacjaException>(() =>
            Serwis(Uzytkownicy.Pracownik).DodajAsync(Poprawne() with { Ilosc = 1.234m }));

    [Fact]
    public async Task Dodaj_IloscPonadZakresKolumny_RzucaWalidacje() =>
        await Assert.ThrowsAsync<WalidacjaException>(() =>
            Serwis(Uzytkownicy.Pracownik).DodajAsync(Poprawne() with { Ilosc = 100_000_000m }));

    [Fact]
    public async Task Dodaj_ZeroIDwaMiejscaPoPrzecinku_SaDozwolone()
    {
        var s = Serwis(Uzytkownicy.Pracownik);
        await s.DodajAsync(Poprawne() with { Ilosc = 0m });
        await s.DodajAsync(Poprawne() with { Ilosc = 0.25m });
        Assert.Equal(2, _repo.Dodane.Count);
    }

    [Fact]
    public async Task Zmien_Pracownik_ZapisujeNowaIlosc()
    {
        await Serwis(Uzytkownicy.Pracownik).ZmienAsync(3, Poprawne() with { Ilosc = 80m });

        var (id, dane, aktor) = Assert.Single(_repo.Zmienione);
        Assert.Equal(3, id);
        Assert.Equal(80m, dane.Ilosc);
        Assert.Equal(Uzytkownicy.Pracownik.Id, aktor);
    }

    [Theory]
    [InlineData(Rola.Kierownik, true)]
    [InlineData(Rola.Pracownik, true)]
    [InlineData(Rola.Wolontariusz, false)]
    public async Task Pobierz_DostepTylkoDlaKierownikaIPracownika(Rola rola, bool dozwolone)
    {
        var u = rola switch { Rola.Kierownik => Uzytkownicy.Kierownik, Rola.Pracownik => Uzytkownicy.Pracownik, _ => Uzytkownicy.Wolontariusz };
        var filtr = new FiltrZasobow(KategoriaZasobu.Karma, "karma");

        if (dozwolone)
        {
            await Serwis(u).PobierzAsync(filtr);
            Assert.Equal(filtr, _repo.OstatniFiltr);
        }
        else
        {
            await Assert.ThrowsAsync<BrakUprawnienException>(() => Serwis(u).PobierzAsync(filtr));
            Assert.Null(_repo.OstatniFiltr);
        }
    }
}
