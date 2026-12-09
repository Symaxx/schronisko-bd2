using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;
using Schronisko.Core.Tests.Pomocnicze;

namespace Schronisko.Core.Tests;

[Trait("Przypadek", "PU01")]
public class ZadaniaTests
{
    private readonly FakeZegar _zegar = new();
    private readonly FakeZadanieRepo _repo = new();

    private ZadanieSerwis Serwis(Uzytkownik? u) => new(_repo, Uzytkownicy.ZalogowanaSesja(u), _zegar);

    [Fact]
    public async Task Pobierz_Wolontariusz_WidziTylkoWlasneZadania()
    {
        await Serwis(Uzytkownicy.Wolontariusz).PobierzAsync(tylkoNiewykonane: true);

        Assert.Equal(new FiltrZadan(Uzytkownicy.Wolontariusz.Id, true), _repo.OstatniFiltr);
    }

    [Fact]
    public async Task Wykonaj_WlasneZadanie_ZapisujeWykonawceCzasINotatke()
    {
        _repo.Zadania[1] = FakeZadanieRepo.Przyklad(1, Uzytkownicy.Wolontariusz.Id);

        await Serwis(Uzytkownicy.Wolontariusz).WykonajAsync(1, "  Zjadł całą porcję ");

        var wpis = Assert.Single(_repo.Wykonane);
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
    public async Task Wykonaj_ZadanieJuzWykonane_RzucaKonflikt()
    {
        _repo.Zadania[1] = FakeZadanieRepo.Przyklad(1, Uzytkownicy.Wolontariusz.Id, wykonano: _zegar.Teraz);

        await Assert.ThrowsAsync<KonfliktDanychException>(
            () => Serwis(Uzytkownicy.Wolontariusz).WykonajAsync(1, null));
        Assert.Empty(_repo.Wykonane);
    }
}
