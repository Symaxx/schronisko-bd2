using Schronisko.Core.Domena;

namespace Schronisko.Core.Abstrakcje;

// Parametr idAktora = osoba wykonująca operację (trafia do DziennikZdarzen).

public interface IOsobaRepozytorium
{
    Task<Uzytkownik?> ZnajdzPoHashuAsync(string hashKodu, CancellationToken ct = default);

    /// <summary>Wszystkie osoby wraz z danymi kontaktowymi (tylko dla kierownika).</summary>
    Task<IReadOnlyList<OsobaInfo>> PobierzWszystkieAsync(CancellationToken ct = default);

    /// <summary>Aktywni wolontariusze BEZ danych kontaktowych (do przypisywania zadań).</summary>
    Task<IReadOnlyList<OsobaInfo>> PobierzAktywnychWolontariuszyAsync(CancellationToken ct = default);

    /// <exception cref="KonfliktDanychException">Numer karty jest już przypisany do aktywnego konta.</exception>
    Task<int> DodajAsync(DaneOsoby dane, string hashKodu, int idAktora, CancellationToken ct = default);

    Task ZmienAsync(int id, DaneOsoby dane, int idAktora, CancellationToken ct = default);
    Task UstawAktywnoscAsync(int id, bool aktywna, int idAktora, CancellationToken ct = default);
    Task AnonimizujAsync(int id, int idAktora, CancellationToken ct = default);
}

public interface IZwierzeRepozytorium
{
    Task<IReadOnlyList<Zwierze>> PobierzAsync(FiltrZwierzat filtr, CancellationToken ct = default);
    Task<Zwierze?> PobierzPoIdAsync(int id, CancellationToken ct = default);
    Task<int> DodajAsync(DaneZwierzecia dane, int idAktora, CancellationToken ct = default);
    Task ZmienAsync(int id, DaneZwierzecia dane, int idAktora, CancellationToken ct = default);
}

public interface IWizytaRepozytorium
{
    Task<IReadOnlyList<Wizyta>> PobierzAsync(int? idZwierzecia, CancellationToken ct = default);
    Task<int> PlanujAsync(NowaWizyta wizyta, int idAktora, CancellationToken ct = default);

    /// <returns>false, jeśli wizyta nie istnieje lub została już odnotowana.</returns>
    Task<bool> OdnotujOdbycieAsync(int idWizyty, DateTime kiedy, string diagnoza, string? zalecenia,
        int idAktora, CancellationToken ct = default);
}

public interface IZadanieRepozytorium
{
    Task<IReadOnlyList<Zadanie>> PobierzAsync(FiltrZadan filtr, CancellationToken ct = default);
    Task<Zadanie?> PobierzPoIdAsync(int id, CancellationToken ct = default);
    Task<int> DodajAsync(NoweZadanie zadanie, int idAktora, CancellationToken ct = default);

    /// <returns>false, jeśli zadanie nie istnieje lub było już wykonane.</returns>
    Task<bool> OznaczJakoWykonaneAsync(int id, int idWykonawcy, DateTime kiedy, string? notatka,
        CancellationToken ct = default);
}

public interface IZasobRepozytorium
{
    Task<IReadOnlyList<Zasob>> PobierzAsync(FiltrZasobow filtr, CancellationToken ct = default);
    Task<int> DodajAsync(DaneZasobu dane, int idAktora, CancellationToken ct = default);
    Task ZmienAsync(int id, DaneZasobu dane, int idAktora, CancellationToken ct = default);
}
