using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;
using Schronisko.Core.Tests.Pomocnicze;

namespace Schronisko.Core.Tests;

[Trait("Przypadek", "Zasoby")]
public class ZasobyTests
{
    private readonly FakeZasobRepo _repo = new();

    private ZasobSerwis Serwis(Uzytkownik? u) => new(_repo, Uzytkownicy.ZalogowanaSesja(u));

    private static DaneZasobu Poprawne() => new("Karma sucha dla psów", KategoriaZasobu.Karma, 120.5m, "kg");

    [Fact]
    public async Task Dodaj_Pracownik_ZapisujeZasobZIdWykonawcy()
    {
        await Serwis(Uzytkownicy.Pracownik).DodajAsync(Poprawne());

        var (dane, aktor) = Assert.Single(_repo.Dodane);
        Assert.Equal(120.5m, dane.Ilosc);
        Assert.Equal(Uzytkownicy.Pracownik.Id, aktor);
    }

    [Fact]
    public async Task Dodaj_UjemnaIlosc_RzucaWalidacje()
    {
        await Assert.ThrowsAsync<WalidacjaException>(
            () => Serwis(Uzytkownicy.Pracownik).DodajAsync(Poprawne() with { Ilosc = -1m }));
        Assert.Empty(_repo.Dodane);
    }
}
