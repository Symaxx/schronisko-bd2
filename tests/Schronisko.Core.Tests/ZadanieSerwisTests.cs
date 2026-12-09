using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;
using Schronisko.Core.Tests.Pomocnicze;

namespace Schronisko.Core.Tests;

public class ZadanieSerwisTests
{
    private readonly FakeZegar _zegar = new();
    private readonly FakeZadanieRepo _repo = new();

    private ZadanieSerwis Serwis(Uzytkownik? u) => new(_repo, Uzytkownicy.ZalogowanaSesja(u), _zegar);

    // ---------- Widoczność zadań ----------

    [Fact]
    public async Task Pobierz_Wolontariusz_WidziTylkoWlasneZadania()
    {
        await Serwis(Uzytkownicy.Wolontariusz).PobierzAsync(tylkoNiewykonane: true);

        Assert.Equal(new FiltrZadan(Uzytkownicy.Wolontariusz.Id, true), _repo.OstatniFiltr);
    }

    [Theory]
    [InlineData(Rola.Pracownik)]
    [InlineData(Rola.Kierownik)]
    public async Task Pobierz_PracownikIKierownik_WidzaWszystkieZadania(Rola rola)
    {
        var u = rola == Rola.Kierownik ? Uzytkownicy.Kierownik : Uzytkownicy.Pracownik;
        await Serwis(u).PobierzAsync(tylkoNiewykonane: false);

        Assert.Equal(new FiltrZadan(null, false), _repo.OstatniFiltr);
    }

    [Fact]
    public async Task Pobierz_BezLogowania_RzucaBrakUprawnien() =>
        await Assert.ThrowsAsync<BrakUprawnienException>(() => Serwis(null).PobierzAsync(false));

    // ---------- UC-03: wykonanie zadania ----------

    [Fact]
    public async Task Wykonaj_WlasneZadanieWolontariusza_ZapisujeWykonanie()
    {
        _repo.Zadania[1] = FakeZadanieRepo.Przyklad(1, Uzytkownicy.Wolontariusz.Id);

        await Serwis(Uzytkownicy.Wolontariusz).WykonajAsync(1, "  Zjadł całą porcję ");

        var wpis = Assert.Single(_repo.Wykonane);
        Assert.Equal(1, wpis.Id);
        Assert.Equal(Uzytkownicy.Wolontariusz.Id, wpis.Wykonawca);
        Assert.Equal(_zegar.Teraz, wpis.Kiedy);
        Assert.Equal("Zjadł całą porcję", wpis.Notatka);
    }

    [Fact]
    public async Task Wykonaj_ZadanieInnegoWolontariusza_RzucaBrakUprawnien()
    {
        _repo.Zadania[1] = FakeZadanieRepo.Przyklad(1, Uzytkownicy.InnyWolontariusz.Id);

        await Assert.ThrowsAsync<BrakUprawnienException>(
            () => Serwis(Uzytkownicy.Wolontariusz).WykonajAsync(1, null));
        Assert.Empty(_repo.Wykonane);
    }

    [Fact]
    public async Task Wykonaj_NieprzypisaneZadanie_WolontariuszNieMozeJegoWykonac()
    {
        _repo.Zadania[1] = FakeZadanieRepo.Przyklad(1, wolontariusz: null);

        await Assert.ThrowsAsync<BrakUprawnienException>(
            () => Serwis(Uzytkownicy.Wolontariusz).WykonajAsync(1, null));
    }

    [Theory]
    [InlineData(Rola.Pracownik)]
    [InlineData(Rola.Kierownik)]
    public async Task Wykonaj_RolaInnaNizWolontariusz_RzucaBrakUprawnien(Rola rola)
    {
        var u = rola == Rola.Kierownik ? Uzytkownicy.Kierownik : Uzytkownicy.Pracownik;
        _repo.Zadania[1] = FakeZadanieRepo.Przyklad(1, Uzytkownicy.Wolontariusz.Id);

        await Assert.ThrowsAsync<BrakUprawnienException>(() => Serwis(u).WykonajAsync(1, null));
        Assert.Empty(_repo.Wykonane);
    }

    [Fact]
    public async Task Wykonaj_ZadanieJuzWykonane_RzucaKonflikt()
    {
        _repo.Zadania[1] = FakeZadanieRepo.Przyklad(1, Uzytkownicy.Wolontariusz.Id, wykonano: _zegar.Teraz);

        await Assert.ThrowsAsync<KonfliktDanychException>(
            () => Serwis(Uzytkownicy.Wolontariusz).WykonajAsync(1, null));
        Assert.Empty(_repo.Wykonane);
    }

    [Fact]
    public async Task Wykonaj_NieistniejaceZadanie_RzucaNieZnaleziono() =>
        await Assert.ThrowsAsync<NieZnalezionoException>(() => Serwis(Uzytkownicy.Wolontariusz).WykonajAsync(999, null));

    [Fact]
    public async Task Wykonaj_ZaDlugaNotatka_RzucaWalidacje() =>
        await Assert.ThrowsAsync<WalidacjaException>(
            () => Serwis(Uzytkownicy.Wolontariusz).WykonajAsync(1, new string('x', 501)));

    // ---------- Zlecanie ----------

    [Fact]
    public async Task Zlec_Pracownik_ZapisujeZadanie()
    {
        var id = await Serwis(Uzytkownicy.Pracownik).ZlecAsync(
            new NoweZadanie(1, Uzytkownicy.Wolontariusz.Id, TypZadania.Sprzatanie, new DateTime(2026, 11, 27, 9, 0, 0), "Kojec 3"));

        Assert.Equal(55, id);
        var (zadanie, aktor) = Assert.Single(_repo.Dodane);
        Assert.Equal(TypZadania.Sprzatanie, zadanie.Typ);
        Assert.Equal(Uzytkownicy.Pracownik.Id, aktor);
    }

    [Theory]
    [InlineData(Rola.Wolontariusz)]
    [InlineData(Rola.Kierownik)]
    public async Task Zlec_RolaBezUprawnien_RzucaBrakUprawnien(Rola rola)
    {
        var u = rola == Rola.Kierownik ? Uzytkownicy.Kierownik : Uzytkownicy.Wolontariusz;
        await Assert.ThrowsAsync<BrakUprawnienException>(() => Serwis(u).ZlecAsync(
            new NoweZadanie(1, null, TypZadania.Karmienie, new DateTime(2026, 11, 27), null)));
    }

    [Fact]
    public async Task Zlec_BrakZwierzecia_RzucaWalidacje() =>
        await Assert.ThrowsAsync<WalidacjaException>(() => Serwis(Uzytkownicy.Pracownik).ZlecAsync(
            new NoweZadanie(0, null, TypZadania.Karmienie, new DateTime(2026, 11, 27), null)));
}
