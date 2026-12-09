using Schronisko.Core.Abstrakcje;
using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;

namespace Schronisko.Core.Tests.Pomocnicze;

public static class Uzytkownicy
{
    public static readonly Uzytkownik Kierownik = new(1, "Anna", "Kowalska", Rola.Kierownik);
    public static readonly Uzytkownik Pracownik = new(2, "Marek", "Nowak", Rola.Pracownik);
    public static readonly Uzytkownik Wolontariusz = new(4, "Jan", "Wisniewski", Rola.Wolontariusz);
    public static readonly Uzytkownik InnyWolontariusz = new(5, "Kasia", "Wojcik", Rola.Wolontariusz);

    public static Sesja ZalogowanaSesja(Uzytkownik? uzytkownik)
    {
        var sesja = new Sesja();
        if (uzytkownik is not null) sesja.Zaloguj(uzytkownik);
        return sesja;
    }
}

public sealed class FakeZegar : IZegar
{
    public DateTime Teraz { get; set; } = new(2026, 11, 26, 10, 0, 0);
}

public sealed class FakeZwierzeRepo : IZwierzeRepozytorium
{
    public List<(DaneZwierzecia Dane, int Aktor)> Dodane { get; } = [];
    public List<(int Id, DaneZwierzecia Dane, int Aktor)> Zmienione { get; } = [];
    public Dictionary<int, Zwierze> Zwierzeta { get; } = new();
    public FiltrZwierzat? OstatniFiltr { get; private set; }
    public int ZwracaneId { get; set; } = 100;

    public Task<IReadOnlyList<Zwierze>> PobierzAsync(FiltrZwierzat filtr, CancellationToken ct = default)
    {
        OstatniFiltr = filtr;
        return Task.FromResult<IReadOnlyList<Zwierze>>([]);
    }

    public Task<Zwierze?> PobierzPoIdAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Zwierzeta.GetValueOrDefault(id));

    public Task<int> DodajAsync(DaneZwierzecia dane, int idAktora, CancellationToken ct = default)
    {
        Dodane.Add((dane, idAktora));
        return Task.FromResult(ZwracaneId);
    }

    public Task ZmienAsync(int id, DaneZwierzecia dane, int idAktora, CancellationToken ct = default)
    {
        Zmienione.Add((id, dane, idAktora));
        return Task.CompletedTask;
    }

}

public sealed class FakeWizytaRepo : IWizytaRepozytorium
{
    public List<(NowaWizyta Wizyta, int Aktor)> Zaplanowane { get; } = [];
    public List<(int Id, DateTime Kiedy, string Diagnoza, string? Zalecenia, int Aktor)> Odnotowane { get; } = [];
    public bool OdnotowanieSieUdaje { get; set; } = true;

    public Task<IReadOnlyList<Wizyta>> PobierzAsync(int? idZwierzecia, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Wizyta>>([]);

    public Task<int> PlanujAsync(NowaWizyta wizyta, int idAktora, CancellationToken ct = default)
    {
        Zaplanowane.Add((wizyta, idAktora));
        return Task.FromResult(7);
    }

    public Task<bool> OdnotujOdbycieAsync(int idWizyty, DateTime kiedy, string diagnoza, string? zalecenia,
        int idAktora, CancellationToken ct = default)
    {
        if (OdnotowanieSieUdaje) Odnotowane.Add((idWizyty, kiedy, diagnoza, zalecenia, idAktora));
        return Task.FromResult(OdnotowanieSieUdaje);
    }
}

public sealed class FakeZadanieRepo : IZadanieRepozytorium
{
    public Dictionary<int, Zadanie> Zadania { get; } = new();
    public FiltrZadan? OstatniFiltr { get; private set; }
    public List<(NoweZadanie Zadanie, int Aktor)> Dodane { get; } = [];
    public List<(int Id, int Wykonawca, DateTime Kiedy, string? Notatka)> Wykonane { get; } = [];

    public Task<IReadOnlyList<Zadanie>> PobierzAsync(FiltrZadan filtr, CancellationToken ct = default)
    {
        OstatniFiltr = filtr;
        return Task.FromResult<IReadOnlyList<Zadanie>>(Zadania.Values.ToList());
    }

    public Task<Zadanie?> PobierzPoIdAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Zadania.GetValueOrDefault(id));

    public Task<int> DodajAsync(NoweZadanie zadanie, int idAktora, CancellationToken ct = default)
    {
        Dodane.Add((zadanie, idAktora));
        return Task.FromResult(55);
    }

    public Task<bool> OznaczJakoWykonaneAsync(int id, int idWykonawcy, DateTime kiedy, string? notatka,
        CancellationToken ct = default)
    {
        Wykonane.Add((id, idWykonawcy, kiedy, notatka));
        return Task.FromResult(true);
    }

    public static Zadanie Przyklad(int id, int? wolontariusz, DateTime? wykonano = null) =>
        new(id, 1, "Burek", wolontariusz, null, TypZadania.Karmienie, new DateTime(2026, 11, 26, 8, 0, 0),
            wykonano, null, null);
}

public sealed class FakeOsobaRepo : IOsobaRepozytorium
{
    public Dictionary<string, Uzytkownik> PoHashu { get; } = new();
    public List<string> ZapytaneHasze { get; } = [];
    public List<(DaneOsoby Dane, string Hash, int Aktor)> Dodane { get; } = [];
    public List<(int Id, DaneOsoby Dane, int Aktor)> Zmienione { get; } = [];
    public List<(int Id, bool Aktywna, int Aktor)> ZmienioneAktywnosci { get; } = [];
    public List<(int Id, int Aktor)> Zanonimizowane { get; } = [];
    public Exception? WyjatekPrzyDodawaniu { get; set; }
    public int PobraniaWszystkich { get; private set; }
    public int PobraniaWolontariuszy { get; private set; }

    public Task<Uzytkownik?> ZnajdzPoHashuAsync(string hashKodu, CancellationToken ct = default)
    {
        ZapytaneHasze.Add(hashKodu);
        return Task.FromResult(PoHashu.GetValueOrDefault(hashKodu));
    }

    public Task<IReadOnlyList<OsobaInfo>> PobierzWszystkieAsync(CancellationToken ct = default)
    {
        PobraniaWszystkich++;
        return Task.FromResult<IReadOnlyList<OsobaInfo>>([]);
    }

    public Task<IReadOnlyList<OsobaInfo>> PobierzAktywnychWolontariuszyAsync(CancellationToken ct = default)
    {
        PobraniaWolontariuszy++;
        return Task.FromResult<IReadOnlyList<OsobaInfo>>([]);
    }

    public Task<int> DodajAsync(DaneOsoby dane, string hashKodu, int idAktora, CancellationToken ct = default)
    {
        if (WyjatekPrzyDodawaniu is not null) throw WyjatekPrzyDodawaniu;
        Dodane.Add((dane, hashKodu, idAktora));
        return Task.FromResult(77);
    }

    public Task ZmienAsync(int id, DaneOsoby dane, int idAktora, CancellationToken ct = default)
    {
        Zmienione.Add((id, dane, idAktora));
        return Task.CompletedTask;
    }

    public Task UstawAktywnoscAsync(int id, bool aktywna, int idAktora, CancellationToken ct = default)
    {
        ZmienioneAktywnosci.Add((id, aktywna, idAktora));
        return Task.CompletedTask;
    }

    public Task AnonimizujAsync(int id, int idAktora, CancellationToken ct = default)
    {
        Zanonimizowane.Add((id, idAktora));
        return Task.CompletedTask;
    }
}

public sealed class FakeZasobRepo : IZasobRepozytorium
{
    public List<(DaneZasobu Dane, int Aktor)> Dodane { get; } = [];
    public List<(int Id, DaneZasobu Dane, int Aktor)> Zmienione { get; } = [];
    public FiltrZasobow? OstatniFiltr { get; private set; }

    public Task<IReadOnlyList<Zasob>> PobierzAsync(FiltrZasobow filtr, CancellationToken ct = default)
    {
        OstatniFiltr = filtr;
        return Task.FromResult<IReadOnlyList<Zasob>>([]);
    }

    public Task<int> DodajAsync(DaneZasobu dane, int idAktora, CancellationToken ct = default)
    {
        Dodane.Add((dane, idAktora));
        return Task.FromResult(9);
    }

    public Task ZmienAsync(int id, DaneZasobu dane, int idAktora, CancellationToken ct = default)
    {
        Zmienione.Add((id, dane, idAktora));
        return Task.CompletedTask;
    }
}
