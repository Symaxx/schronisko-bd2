using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;
using Schronisko.Core.Tests.Pomocnicze;

namespace Schronisko.Core.Tests;

public class OsobySerwisTests
{
    private readonly FakeOsobaRepo _repo = new();
    private readonly Sha256HaszerKodu _haszer = new();

    private OsobySerwis Serwis(Uzytkownik? u) => new(_repo, _haszer, Uzytkownicy.ZalogowanaSesja(u));

    private static DaneOsoby Poprawne() => new("Ewa", "Lis", Rola.Wolontariusz, "ewa@schronisko.local");

    // ---------- PU03: przyjęcie osoby ----------

    [Fact]
    public async Task Przyjmij_Kierownik_ZapisujeOsobeZHaszemKodu()
    {
        var id = await Serwis(Uzytkownicy.Kierownik).PrzyjmijAsync(Poprawne(), "  KARTA777  ");

        Assert.Equal(77, id);
        var (dane, hash, aktor) = Assert.Single(_repo.Dodane);
        Assert.Equal("Ewa", dane.Imie);
        Assert.Equal(_haszer.Zahaszuj("KARTA777"), hash);
        Assert.Equal(Uzytkownicy.Kierownik.Id, aktor);
    }

    [Fact]
    public async Task Przyjmij_DoRepozytoriumNigdyNieTrafiaJawnyKod()
    {
        await Serwis(Uzytkownicy.Kierownik).PrzyjmijAsync(Poprawne(), "KARTA777");
        Assert.NotEqual("KARTA777", Assert.Single(_repo.Dodane).Hash);
    }

    [Theory]
    [InlineData(Rola.Pracownik)]
    [InlineData(Rola.Wolontariusz)]
    public async Task Przyjmij_RolaInnaNizKierownik_RzucaBrakUprawnien(Rola rola)
    {
        var u = rola == Rola.Pracownik ? Uzytkownicy.Pracownik : Uzytkownicy.Wolontariusz;
        await Assert.ThrowsAsync<BrakUprawnienException>(() => Serwis(u).PrzyjmijAsync(Poprawne(), "KARTA777"));
        Assert.Empty(_repo.Dodane);
    }

    [Fact]
    public async Task Przyjmij_RolaKierownik_RzucaWalidacje_BoKierownikJestJeden() =>
        await Assert.ThrowsAsync<WalidacjaException>(() =>
            Serwis(Uzytkownicy.Kierownik).PrzyjmijAsync(Poprawne() with { Rola = Rola.Kierownik }, "KARTA777"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ab12")]                      // za krótki
    public async Task Przyjmij_NiepoprawnyKodKarty_RzucaWalidacje(string? kod)
    {
        await Assert.ThrowsAsync<WalidacjaException>(() => Serwis(Uzytkownicy.Kierownik).PrzyjmijAsync(Poprawne(), kod));
        Assert.Empty(_repo.Dodane);
    }

    [Fact]
    public async Task Przyjmij_PusteImieINazwisko_ZwracaObaBledy()
    {
        var ex = await Assert.ThrowsAsync<WalidacjaException>(() => Serwis(Uzytkownicy.Kierownik)
            .PrzyjmijAsync(Poprawne() with { Imie = " ", Nazwisko = "" }, "KARTA777"));
        Assert.Equal(2, ex.Bledy.Count);
    }

    [Fact]
    public async Task Przyjmij_PustyKontaktZapisywanyJakoNull()
    {
        await Serwis(Uzytkownicy.Kierownik).PrzyjmijAsync(Poprawne() with { Kontakt = "   " }, "KARTA777");
        Assert.Null(Assert.Single(_repo.Dodane).Dane.Kontakt);
    }

    [Fact]
    public async Task Przyjmij_DuplikatKarty_PropagujeKonflikt()
    {
        _repo.WyjatekPrzyDodawaniu = new KonfliktDanychException("Ten numer karty jest już przypisany.");
        await Assert.ThrowsAsync<KonfliktDanychException>(() =>
            Serwis(Uzytkownicy.Kierownik).PrzyjmijAsync(Poprawne(), "KARTA001"));
    }

    // ---------- Edycja i zwolnienie ----------

    [Fact]
    public async Task Zmien_Kierownik_ZapisujeZIdAktora()
    {
        await Serwis(Uzytkownicy.Kierownik).ZmienAsync(4, Poprawne() with { Imie = "  Jan  " });

        var (id, dane, aktor) = Assert.Single(_repo.Zmienione);
        Assert.Equal(4, id);
        Assert.Equal("Jan", dane.Imie);
        Assert.Equal(Uzytkownicy.Kierownik.Id, aktor);
    }

    [Fact]
    public async Task Zmien_Pracownik_RzucaBrakUprawnien() =>
        await Assert.ThrowsAsync<BrakUprawnienException>(() => Serwis(Uzytkownicy.Pracownik).ZmienAsync(4, Poprawne()));

    [Fact]
    public async Task Zmien_NadanieRoliKierownik_RzucaWalidacje() =>
        await Assert.ThrowsAsync<WalidacjaException>(() =>
            Serwis(Uzytkownicy.Kierownik).ZmienAsync(4, Poprawne() with { Rola = Rola.Kierownik }));

    [Fact]
    public async Task UstawAktywnosc_Zwolnienie_WywolujeRepozytorium()
    {
        await Serwis(Uzytkownicy.Kierownik).UstawAktywnoscAsync(4, aktywna: false);
        Assert.Equal((4, false, Uzytkownicy.Kierownik.Id), Assert.Single(_repo.ZmienioneAktywnosci));
    }

    [Fact]
    public async Task UstawAktywnosc_WlasneKonto_RzucaWalidacje()
    {
        await Assert.ThrowsAsync<WalidacjaException>(() =>
            Serwis(Uzytkownicy.Kierownik).UstawAktywnoscAsync(Uzytkownicy.Kierownik.Id, false));
        Assert.Empty(_repo.ZmienioneAktywnosci);
    }

    [Fact]
    public async Task UstawAktywnosc_Pracownik_RzucaBrakUprawnien() =>
        await Assert.ThrowsAsync<BrakUprawnienException>(() => Serwis(Uzytkownicy.Pracownik).UstawAktywnoscAsync(4, false));

    // ---------- Anonimizacja (RODO) ----------

    [Fact]
    public async Task Anonimizuj_Kierownik_WywolujeRepozytoriumZIdAktora()
    {
        await Serwis(Uzytkownicy.Kierownik).AnonimizujAsync(4);
        Assert.Equal((4, Uzytkownicy.Kierownik.Id), Assert.Single(_repo.Zanonimizowane));
    }

    [Theory]
    [InlineData(Rola.Pracownik)]
    [InlineData(Rola.Wolontariusz)]
    public async Task Anonimizuj_RolaInnaNizKierownik_RzucaBrakUprawnien(Rola rola)
    {
        var u = rola == Rola.Pracownik ? Uzytkownicy.Pracownik : Uzytkownicy.Wolontariusz;
        await Assert.ThrowsAsync<BrakUprawnienException>(() => Serwis(u).AnonimizujAsync(4));
        Assert.Empty(_repo.Zanonimizowane);
    }

    [Fact]
    public async Task Anonimizuj_WlasneKonto_RzucaWalidacje()
    {
        await Assert.ThrowsAsync<WalidacjaException>(() =>
            Serwis(Uzytkownicy.Kierownik).AnonimizujAsync(Uzytkownicy.Kierownik.Id));
        Assert.Empty(_repo.Zanonimizowane);
    }

    // ---------- Listy (N09: dane kontaktowe tylko dla kierownika) ----------

    [Fact]
    public async Task PobierzWszystkie_Kierownik_Dziala()
    {
        await Serwis(Uzytkownicy.Kierownik).PobierzWszystkieAsync();
        Assert.Equal(1, _repo.PobraniaWszystkich);
    }

    [Theory]
    [InlineData(Rola.Pracownik)]
    [InlineData(Rola.Wolontariusz)]
    public async Task PobierzWszystkie_RolaInnaNizKierownik_RzucaBrakUprawnien(Rola rola)
    {
        var u = rola == Rola.Pracownik ? Uzytkownicy.Pracownik : Uzytkownicy.Wolontariusz;
        await Assert.ThrowsAsync<BrakUprawnienException>(() => Serwis(u).PobierzWszystkieAsync());
        Assert.Equal(0, _repo.PobraniaWszystkich);
    }

    [Fact]
    public async Task PobierzWolontariuszy_Pracownik_UzywaListyBezDanychKontaktowych()
    {
        await Serwis(Uzytkownicy.Pracownik).PobierzWolontariuszyAsync();
        Assert.Equal(1, _repo.PobraniaWolontariuszy);
        Assert.Equal(0, _repo.PobraniaWszystkich);
    }

    [Fact]
    public async Task PobierzWolontariuszy_Wolontariusz_RzucaBrakUprawnien() =>
        await Assert.ThrowsAsync<BrakUprawnienException>(() => Serwis(Uzytkownicy.Wolontariusz).PobierzWolontariuszyAsync());
}
