using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;
using Schronisko.Core.Tests.Pomocnicze;

namespace Schronisko.Core.Tests;

[Trait("Przypadek", "PU03")]
public class OsobyTests
{
    private readonly FakeOsobaRepo _repo = new();
    private readonly Sha256HaszerKodu _haszer = new();

    private OsobySerwis Serwis(Uzytkownik? u) => new(_repo, _haszer, Uzytkownicy.ZalogowanaSesja(u));

    private static DaneOsoby Poprawne() => new("Ewa", "Lis", Rola.Wolontariusz, "ewa@schronisko.local");

    // ----- PU03: przyjęcie nowej osoby -----

    [Fact]
    public async Task Przyjmij_Kierownik_ZapisujeOsobeZHaszemKarty_NigdyZJawnymKodem()
    {
        var id = await Serwis(Uzytkownicy.Kierownik).PrzyjmijAsync(Poprawne(), "KARTA777");

        Assert.Equal(77, id);
        var (dane, hash, aktor) = Assert.Single(_repo.Dodane);
        Assert.Equal("Ewa", dane.Imie);
        Assert.Equal(_haszer.Zahaszuj("KARTA777"), hash);
        Assert.NotEqual("KARTA777", hash);
        Assert.Equal(Uzytkownicy.Kierownik.Id, aktor);
    }

    [Fact]
    public async Task Przyjmij_RolaKierownik_RzucaWalidacje_BoKierownikJestJeden() =>
        await Assert.ThrowsAsync<WalidacjaException>(() => Serwis(Uzytkownicy.Kierownik)
            .PrzyjmijAsync(Poprawne() with { Rola = Rola.Kierownik }, "KARTA777"));

    [Fact]
    public async Task Przyjmij_DuplikatNumeruKarty_PropagujeKonflikt()
    {
        _repo.WyjatekPrzyDodawaniu = new KonfliktDanychException("Ten numer karty jest już przypisany.");

        await Assert.ThrowsAsync<KonfliktDanychException>(
            () => Serwis(Uzytkownicy.Kierownik).PrzyjmijAsync(Poprawne(), "KARTA001"));
    }

    // ----- Anonimizacja danych (RODO) -----

    [Fact]
    public async Task Anonimizuj_Kierownik_WywolujeRepozytoriumZIdWykonawcy()
    {
        await Serwis(Uzytkownicy.Kierownik).AnonimizujAsync(4);

        Assert.Equal((4, Uzytkownicy.Kierownik.Id), Assert.Single(_repo.Zanonimizowane));
    }

    [Fact]
    public async Task Anonimizuj_WlasneKonto_RzucaWalidacje()
    {
        await Assert.ThrowsAsync<WalidacjaException>(
            () => Serwis(Uzytkownicy.Kierownik).AnonimizujAsync(Uzytkownicy.Kierownik.Id));
        Assert.Empty(_repo.Zanonimizowane);
    }
}
