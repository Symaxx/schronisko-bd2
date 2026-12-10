namespace Schronisko.Core.Domena;

// ----- Osoby -----
public sealed record Uzytkownik(int Id, string Imie, string Nazwisko, Rola Rola)
{
    public string PelneNazwisko => $"{Imie} {Nazwisko}";
}

/// <summary>Dane osoby edytowalne przez kierownika (bez numeru karty).</summary>
public sealed record DaneOsoby(string Imie, string Nazwisko, Rola Rola, string? Kontakt);

public sealed record OsobaInfo(
    int Id, string Imie, string Nazwisko, Rola Rola, string? Kontakt, bool CzyAktywna, bool CzyZanonimizowany)
{
    public string PelneNazwisko => $"{Imie} {Nazwisko}";

    public DaneOsoby ToDane() => new(Imie, Nazwisko, Rola, Kontakt);
}

// ----- Zwierzęta -----
public sealed record DaneZwierzecia(
    string Imie, Gatunek Gatunek, string? Rasa, DateOnly DataPrzyjecia, DateOnly? DataOddania,
    string Status, string? StanZdrowia, string? NotatkiOpieki);

public sealed record Zwierze(
    int Id, string Imie, Gatunek Gatunek, string? Rasa, DateOnly DataPrzyjecia, DateOnly? DataOddania,
    string Status, string? StanZdrowia, string? NotatkiOpieki)
{
    public string Opis => $"{Imie} ({Gatunek})";

    public DaneZwierzecia ToDane() =>
        new(Imie, Gatunek, Rasa, DataPrzyjecia, DataOddania, Status, StanZdrowia, NotatkiOpieki);
}

// ----- Wizyty medyczne -----
public sealed record Wizyta(
    int Id, int IdZwierzecia, string ImieZwierzecia, DateTime DataPlanowana,
    DateTime? DataOdbycia, string? Diagnoza, string? Zalecenia)
{
    public bool Odbyta => DataOdbycia.HasValue;
}

public sealed record NowaWizyta(int IdZwierzecia, DateTime DataPlanowana, string? Zalecenia);

// ----- Zadania (karmienie, sprzątanie) -----
public sealed record Zadanie(
    int Id, int IdZwierzecia, string ImieZwierzecia, int? PrzypisanyWolontariuszId, string? Wolontariusz,
    TypZadania Typ, DateTime TerminPlanowany, DateTime? DataWykonania, int? WykonalId, string? Notatka)
{
    public bool Wykonane => DataWykonania.HasValue;
}

public sealed record NoweZadanie(
    int IdZwierzecia, int? PrzypisanyWolontariuszId, TypZadania Typ, DateTime TerminPlanowany, string? Notatka);

// ----- Zasoby -----
public sealed record Zasob(int Id, string Nazwa, KategoriaZasobu Kategoria, decimal Ilosc, string Jednostka);

public sealed record DaneZasobu(string Nazwa, KategoriaZasobu Kategoria, decimal Ilosc, string Jednostka);

// ----- Filtry -----
public sealed record FiltrZwierzat(Gatunek? Gatunek = null, string? Fraza = null);

public sealed record FiltrZadan(int? WolontariuszId = null, bool TylkoNiewykonane = false);

public sealed record FiltrZasobow(KategoriaZasobu? Kategoria = null, string? Fraza = null);
