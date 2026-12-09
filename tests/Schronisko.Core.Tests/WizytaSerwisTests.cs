using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;
using Schronisko.Core.Tests.Pomocnicze;
using Schronisko.Core.Bezpieczenstwo;

namespace Schronisko.Core.Tests;

public class WizytaSerwisTests
{
    private readonly FakeZegar _zegar = new();   // 2026-11-26 10:00
    private readonly FakeWizytaRepo _repo = new();

    private WizytaSerwis Serwis(Uzytkownik? u) => new(_repo, Uzytkownicy.ZalogowanaSesja(u), _zegar);

    // ---------- UC-02: planowanie ----------

    [Fact]
    public async Task Zaplanuj_PoprawnaWizyta_ZapisujeZIdAutora()
    {
        var id = await Serwis(Uzytkownicy.Pracownik)
            .ZaplanujAsync(new NowaWizyta(4, new DateTime(2026, 11, 28, 9, 0, 0), "  szczepienie  "));

        Assert.Equal(7, id);
        var (wizyta, aktor) = Assert.Single(_repo.Zaplanowane);
        Assert.Equal("szczepienie", wizyta.Zalecenia);
        Assert.Equal(Uzytkownicy.Pracownik.Id, aktor);
    }

    [Fact]
    public async Task Zaplanuj_DataZPrzeszlosci_RzucaWalidacje()
    {
        await Assert.ThrowsAsync<WalidacjaException>(() => Serwis(Uzytkownicy.Pracownik)
            .ZaplanujAsync(new NowaWizyta(4, new DateTime(2026, 11, 25, 12, 0, 0), null)));
        Assert.Empty(_repo.Zaplanowane);
    }

    [Fact]
    public async Task Zaplanuj_DzisiejszaGodzinaWczesniejszaNizTeraz_JestDozwolona()
    {
        await Serwis(Uzytkownicy.Pracownik)
            .ZaplanujAsync(new NowaWizyta(4, new DateTime(2026, 11, 26, 8, 0, 0), null));
        Assert.Single(_repo.Zaplanowane);
    }

    [Fact]
    public async Task Zaplanuj_BrakWybranegoZwierzecia_RzucaWalidacje() =>
        await Assert.ThrowsAsync<WalidacjaException>(() => Serwis(Uzytkownicy.Pracownik)
            .ZaplanujAsync(new NowaWizyta(0, new DateTime(2026, 11, 28), null)));

    [Fact]
    public async Task Zaplanuj_Wolontariusz_RzucaBrakUprawnien() =>
        await Assert.ThrowsAsync<BrakUprawnienException>(() => Serwis(Uzytkownicy.Wolontariusz)
            .ZaplanujAsync(new NowaWizyta(4, new DateTime(2026, 11, 28), null)));

    [Fact]
    public async Task Pobierz_Wolontariusz_RzucaBrakUprawnien() =>
        await Assert.ThrowsAsync<BrakUprawnienException>(() => Serwis(Uzytkownicy.Wolontariusz).PobierzAsync());

    // ---------- Odnotowanie odbycia ----------

    [Fact]
    public async Task OdnotujOdbycie_UstawiaCzasZZegara()
    {
        await Serwis(Uzytkownicy.Pracownik).OdnotujOdbycieAsync(3, "Zdrowy", null);

        var wpis = Assert.Single(_repo.Odnotowane);
        Assert.Equal(_zegar.Teraz, wpis.Kiedy);
        Assert.Equal("Zdrowy", wpis.Diagnoza);
        Assert.Equal(Uzytkownicy.Pracownik.Id, wpis.Aktor);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task OdnotujOdbycie_BezDiagnozy_RzucaWalidacje(string? diagnoza) =>
        await Assert.ThrowsAsync<WalidacjaException>(
            () => Serwis(Uzytkownicy.Pracownik).OdnotujOdbycieAsync(3, diagnoza, null));

    [Fact]
    public async Task OdnotujOdbycie_ZaDlugaDiagnoza_RzucaWalidacje() =>
        await Assert.ThrowsAsync<WalidacjaException>(
            () => Serwis(Uzytkownicy.Pracownik).OdnotujOdbycieAsync(3, new string('x', 501), null));

    [Fact]
    public async Task OdnotujOdbycie_WizytaJuzOdnotowanaLubNieistnieje_RzucaKonflikt()
    {
        _repo.OdnotowanieSieUdaje = false;
        await Assert.ThrowsAsync<KonfliktDanychException>(
            () => Serwis(Uzytkownicy.Pracownik).OdnotujOdbycieAsync(3, "Zdrowy", null));
    }
}
