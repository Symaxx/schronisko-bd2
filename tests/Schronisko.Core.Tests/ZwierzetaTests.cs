using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;
using Schronisko.Core.Tests.Pomocnicze;

namespace Schronisko.Core.Tests;

[Trait("Przypadek", "UC-01")]
public class ZwierzetaTests
{
    private readonly FakeZegar _zegar = new();   // 2026-11-26
    private readonly FakeZwierzeRepo _repo = new();

    private ZwierzeSerwis Serwis(Uzytkownik? u) => new(_repo, Uzytkownicy.ZalogowanaSesja(u), _zegar);

    private static DaneZwierzecia Poprawne() => new(
        "Burek", Gatunek.Pies, "Mieszaniec", new DateOnly(2026, 11, 20), null,
        StatusZwierzecia.WSchronisku, "Dobry", null);

    private static Zwierze WSchronisku() => new(
        3, "Rex", Gatunek.Pies, "Owczarek", new DateOnly(2026, 11, 1), null, StatusZwierzecia.WSchronisku, "Dobry", null);

    // ----- Przyjęcie zwierzęcia -----

    [Fact]
    public async Task Przyjmij_PoprawneDane_ZapisujeZIdPracownika()
    {
        var id = await Serwis(Uzytkownicy.Pracownik).PrzyjmijAsync(Poprawne() with { Imie = "  Burek  " });

        Assert.Equal(100, id);
        var (dane, aktor) = Assert.Single(_repo.Dodane);
        Assert.Equal("Burek", dane.Imie);                       // imię jest przycinane
        Assert.Equal(Uzytkownicy.Pracownik.Id, aktor);          // do dziennika zdarzeń trafia wykonawca
    }

    [Fact]
    public async Task Przyjmij_Wolontariusz_RzucaBrakUprawnien_INicNieZapisuje()
    {
        await Assert.ThrowsAsync<BrakUprawnienException>(
            () => Serwis(Uzytkownicy.Wolontariusz).PrzyjmijAsync(Poprawne()));
        Assert.Empty(_repo.Dodane);
    }

    [Fact]
    public async Task Przyjmij_PusteImie_RzucaWalidacje()
    {
        var ex = await Assert.ThrowsAsync<WalidacjaException>(
            () => Serwis(Uzytkownicy.Pracownik).PrzyjmijAsync(Poprawne() with { Imie = "   " }));

        Assert.Contains(ex.Bledy, b => b.Contains("Imię"));
        Assert.Empty(_repo.Dodane);
    }

    // ----- Oddanie zwierzęcia -----

    [Fact]
    public async Task Oddanie_PoprawneDane_UstawiaStatusIDate_ZachowujacPozostaleDane()
    {
        _repo.Zwierzeta[3] = WSchronisku();

        await Serwis(Uzytkownicy.Pracownik).ZarejestrujOddanieAsync(3, new DateOnly(2026, 11, 25));

        var (id, dane, _) = Assert.Single(_repo.Zmienione);
        Assert.Equal(3, id);
        Assert.Equal(StatusZwierzecia.Oddane, dane.Status);
        Assert.Equal(new DateOnly(2026, 11, 25), dane.DataOddania);
        Assert.Equal("Rex", dane.Imie);
    }

    [Fact]
    public async Task Oddanie_ZwierzeJuzOddane_RzucaKonflikt()
    {
        _repo.Zwierzeta[3] = WSchronisku() with { Status = StatusZwierzecia.Oddane, DataOddania = new DateOnly(2026, 11, 10) };

        await Assert.ThrowsAsync<KonfliktDanychException>(
            () => Serwis(Uzytkownicy.Pracownik).ZarejestrujOddanieAsync(3, new DateOnly(2026, 11, 25)));
        Assert.Empty(_repo.Zmienione);
    }
}
