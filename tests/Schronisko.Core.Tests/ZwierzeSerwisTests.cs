using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;
using Schronisko.Core.Tests.Pomocnicze;

namespace Schronisko.Core.Tests;

public class ZwierzeSerwisTests
{
    private readonly FakeZegar _zegar = new();   // 2026-11-26
    private readonly FakeZwierzeRepo _repo = new();

    private ZwierzeSerwis Serwis(Uzytkownik? zalogowany) => new(_repo, Uzytkownicy.ZalogowanaSesja(zalogowany), _zegar);

    private static DaneZwierzecia Poprawne() => new(
        "Burek", Gatunek.Pies, "Mieszaniec", new DateOnly(2026, 11, 20), null,
        StatusZwierzecia.WSchronisku, "Dobry", null);

    // ---------- UC-01: przyjęcie ----------

    [Fact]
    public async Task Przyjmij_PoprawneDane_ZapisujeIPrzekazujeIdAktora()
    {
        var id = await Serwis(Uzytkownicy.Pracownik).PrzyjmijAsync(Poprawne());

        Assert.Equal(100, id);
        var (dane, aktor) = Assert.Single(_repo.Dodane);
        Assert.Equal("Burek", dane.Imie);
        Assert.Equal(Uzytkownicy.Pracownik.Id, aktor);
    }

    [Fact]
    public async Task Przyjmij_NormalizujeDane_TrimujeImieIPustaRasaToNull()
    {
        await Serwis(Uzytkownicy.Pracownik).PrzyjmijAsync(Poprawne() with { Imie = "  Burek  ", Rasa = "   " });

        var (dane, _) = Assert.Single(_repo.Dodane);
        Assert.Equal("Burek", dane.Imie);
        Assert.Null(dane.Rasa);
    }

    [Fact]
    public async Task Przyjmij_Wolontariusz_RzucaBrakUprawnien_INicNieZapisuje()
    {
        await Assert.ThrowsAsync<BrakUprawnienException>(
            () => Serwis(Uzytkownicy.Wolontariusz).PrzyjmijAsync(Poprawne()));
        Assert.Empty(_repo.Dodane);
    }

    [Fact]
    public async Task Przyjmij_BezLogowania_RzucaBrakUprawnien() =>
        await Assert.ThrowsAsync<BrakUprawnienException>(() => Serwis(null).PrzyjmijAsync(Poprawne()));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("    ")]
    public async Task Przyjmij_PusteImie_RzucaWalidacje(string? imie)
    {
        var ex = await Assert.ThrowsAsync<WalidacjaException>(
            () => Serwis(Uzytkownicy.Pracownik).PrzyjmijAsync(Poprawne() with { Imie = imie! }));

        Assert.Contains(ex.Bledy, b => b.Contains("Imię"));
        Assert.Empty(_repo.Dodane);
    }

    [Fact]
    public async Task Przyjmij_ZaDlugieImie_RzucaWalidacje() =>
        await Assert.ThrowsAsync<WalidacjaException>(
            () => Serwis(Uzytkownicy.Pracownik).PrzyjmijAsync(Poprawne() with { Imie = new string('A', 51) }));

    [Fact]
    public async Task Przyjmij_DataPrzyjeciaZPrzyszlosci_RzucaWalidacje() =>
        await Assert.ThrowsAsync<WalidacjaException>(() => Serwis(Uzytkownicy.Pracownik)
            .PrzyjmijAsync(Poprawne() with { DataPrzyjecia = new DateOnly(2026, 11, 27) }));

    [Fact]
    public async Task Przyjmij_DataPrzyjeciaDzisiaj_JestDozwolona()
    {
        await Serwis(Uzytkownicy.Pracownik)
            .PrzyjmijAsync(Poprawne() with { DataPrzyjecia = new DateOnly(2026, 11, 26) });
        Assert.Single(_repo.Dodane);
    }

    [Fact]
    public async Task Przyjmij_NieprawidlowyGatunek_RzucaWalidacje() =>
        await Assert.ThrowsAsync<WalidacjaException>(() => Serwis(Uzytkownicy.Pracownik)
            .PrzyjmijAsync(Poprawne() with { Gatunek = (Gatunek)99 }));

    [Fact]
    public async Task Przyjmij_NoweZwierzeZeStatusemOddane_RzucaWalidacje() =>
        await Assert.ThrowsAsync<WalidacjaException>(() => Serwis(Uzytkownicy.Pracownik)
            .PrzyjmijAsync(Poprawne() with { Status = StatusZwierzecia.Oddane, DataOddania = new DateOnly(2026, 11, 25) }));

    [Fact]
    public async Task Przyjmij_KilkaBledow_ZwracaWszystkieNaraz()
    {
        var ex = await Assert.ThrowsAsync<WalidacjaException>(() => Serwis(Uzytkownicy.Pracownik)
            .PrzyjmijAsync(Poprawne() with { Imie = "", DataPrzyjecia = new DateOnly(2030, 1, 1) }));
        Assert.True(ex.Bledy.Count >= 2);
    }

    // ---------- Edycja ----------

    [Fact]
    public async Task Zmien_StatusOddaneBezDaty_RzucaWalidacje() =>
        await Assert.ThrowsAsync<WalidacjaException>(() => Serwis(Uzytkownicy.Pracownik)
            .ZmienAsync(1, Poprawne() with { Status = StatusZwierzecia.Oddane, DataOddania = null }));

    [Fact]
    public async Task Zmien_StatusOddaneZPoprawnaData_Zapisuje()
    {
        await Serwis(Uzytkownicy.Pracownik).ZmienAsync(3,
            Poprawne() with { Status = StatusZwierzecia.Oddane, DataOddania = new DateOnly(2026, 11, 25) });

        var (id, dane, aktor) = Assert.Single(_repo.Zmienione);
        Assert.Equal(3, id);
        Assert.Equal(StatusZwierzecia.Oddane, dane.Status);
        Assert.Equal(Uzytkownicy.Pracownik.Id, aktor);
    }

    [Fact]
    public async Task Zmien_DataOddaniaPrzedPrzyjeciem_RzucaWalidacje() =>
        await Assert.ThrowsAsync<WalidacjaException>(() => Serwis(Uzytkownicy.Pracownik).ZmienAsync(1,
            Poprawne() with { Status = StatusZwierzecia.Oddane, DataOddania = new DateOnly(2026, 11, 1) }));

    [Fact]
    public async Task Zmien_DataOddaniaPrzyStatusieWSchronisku_RzucaWalidacje() =>
        await Assert.ThrowsAsync<WalidacjaException>(() => Serwis(Uzytkownicy.Pracownik).ZmienAsync(1,
            Poprawne() with { DataOddania = new DateOnly(2026, 11, 25) }));

    // ---------- Odczyt ----------

    [Fact]
    public async Task Pobierz_PrzekazujeFiltrDoRepozytorium()
    {
        var filtr = new FiltrZwierzat(Gatunek.Kot, "mru");
        await Serwis(Uzytkownicy.Wolontariusz).PobierzAsync(filtr);
        Assert.Equal(filtr, _repo.OstatniFiltr);
    }

    // ---------- Oddanie zwierzęcia ----------

    private Zwierze WSchronisku(int id = 3) => new(
        id, "Rex", Gatunek.Pies, "Owczarek", new DateOnly(2026, 11, 1), null,
        StatusZwierzecia.WSchronisku, "Dobry", null);

    [Fact]
    public async Task Oddanie_UstawiaStatusIDate_ZachowujacPozostaleDane()
    {
        _repo.Zwierzeta[3] = WSchronisku();

        await Serwis(Uzytkownicy.Pracownik).ZarejestrujOddanieAsync(3, new DateOnly(2026, 11, 25));

        var (id, dane, aktor) = Assert.Single(_repo.Zmienione);
        Assert.Equal(3, id);
        Assert.Equal(StatusZwierzecia.Oddane, dane.Status);
        Assert.Equal(new DateOnly(2026, 11, 25), dane.DataOddania);
        Assert.Equal("Rex", dane.Imie);
        Assert.Equal(Uzytkownicy.Pracownik.Id, aktor);
    }

    [Fact]
    public async Task Oddanie_PrzedDataPrzyjecia_RzucaWalidacje()
    {
        _repo.Zwierzeta[3] = WSchronisku();
        await Assert.ThrowsAsync<WalidacjaException>(() =>
            Serwis(Uzytkownicy.Pracownik).ZarejestrujOddanieAsync(3, new DateOnly(2026, 10, 31)));
        Assert.Empty(_repo.Zmienione);
    }

    [Fact]
    public async Task Oddanie_ZPrzyszlosci_RzucaWalidacje()
    {
        _repo.Zwierzeta[3] = WSchronisku();
        await Assert.ThrowsAsync<WalidacjaException>(() =>
            Serwis(Uzytkownicy.Pracownik).ZarejestrujOddanieAsync(3, new DateOnly(2026, 11, 27)));
    }

    [Fact]
    public async Task Oddanie_ZwierzeJuzOddane_RzucaKonflikt()
    {
        _repo.Zwierzeta[3] = WSchronisku() with { Status = StatusZwierzecia.Oddane, DataOddania = new DateOnly(2026, 11, 10) };
        await Assert.ThrowsAsync<KonfliktDanychException>(() =>
            Serwis(Uzytkownicy.Pracownik).ZarejestrujOddanieAsync(3, new DateOnly(2026, 11, 25)));
    }

    [Fact]
    public async Task Oddanie_NieistniejaceZwierze_RzucaNieZnaleziono() =>
        await Assert.ThrowsAsync<NieZnalezionoException>(() =>
            Serwis(Uzytkownicy.Pracownik).ZarejestrujOddanieAsync(999, new DateOnly(2026, 11, 25)));

    [Theory]
    [InlineData(Rola.Wolontariusz)]
    [InlineData(Rola.Kierownik)]
    public async Task Oddanie_RolaBezUprawnien_RzucaBrakUprawnien(Rola rola)
    {
        var u = rola == Rola.Kierownik ? Uzytkownicy.Kierownik : Uzytkownicy.Wolontariusz;
        _repo.Zwierzeta[3] = WSchronisku();
        await Assert.ThrowsAsync<BrakUprawnienException>(() =>
            Serwis(u).ZarejestrujOddanieAsync(3, new DateOnly(2026, 11, 25)));
    }
}
