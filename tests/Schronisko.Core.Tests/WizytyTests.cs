using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;
using Schronisko.Core.Tests.Pomocnicze;

namespace Schronisko.Core.Tests;

[Trait("Przypadek", "PU02")]
public class WizytyTests
{
    private readonly FakeZegar _zegar = new();   // 2026-11-26 10:00
    private readonly FakeWizytaRepo _repo = new();

    private WizytaSerwis Serwis(Uzytkownik? u) => new(_repo, Uzytkownicy.ZalogowanaSesja(u), _zegar);

    [Fact]
    public async Task Zaplanuj_PoprawnaWizyta_ZapisujeZIdAutora()
    {
        var id = await Serwis(Uzytkownicy.Pracownik)
            .ZaplanujAsync(new NowaWizyta(4, new DateTime(2026, 11, 28, 9, 0, 0), "szczepienie"));

        Assert.Equal(7, id);
        var (wizyta, aktor) = Assert.Single(_repo.Zaplanowane);
        Assert.Equal(4, wizyta.IdZwierzecia);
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
    public async Task OdnotujOdbycie_PoprawneDane_ZapisujeCzasZZegaraIDiagnoze()
    {
        await Serwis(Uzytkownicy.Pracownik).OdnotujOdbycieAsync(3, "Zdrowy", "Kontrola za miesiąc");

        var wpis = Assert.Single(_repo.Odnotowane);
        Assert.Equal(_zegar.Teraz, wpis.Kiedy);
        Assert.Equal("Zdrowy", wpis.Diagnoza);
    }

    [Fact]
    public async Task OdnotujOdbycie_BezDiagnozy_RzucaWalidacje_INicNieZapisuje()
    {
        await Assert.ThrowsAsync<WalidacjaException>(
            () => Serwis(Uzytkownicy.Pracownik).OdnotujOdbycieAsync(3, "  ", null));
        Assert.Empty(_repo.Odnotowane);
    }

    [Fact]
    public async Task OdnotujOdbycie_WizytaJuzOdnotowana_RzucaKonflikt()
    {
        _repo.OdnotowanieSieUdaje = false;
        await Assert.ThrowsAsync<KonfliktDanychException>(
            () => Serwis(Uzytkownicy.Pracownik).OdnotujOdbycieAsync(3, "Zdrowy", null));
    }
}
