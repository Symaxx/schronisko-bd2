namespace Schronisko.Core.Domena;

// Nazwy wartości odpowiadają dokładnie wartościom przechowywanym w bazie (CHECK constraints).
public enum Rola { Kierownik, Pracownik, Wolontariusz }

public enum Gatunek { Pies, Kot, Inne }

public enum TypZadania { Karmienie, Sprzatanie }

public enum KategoriaZasobu { Karma, Zabawki, Higiena, Inne }

public static class StatusZwierzecia
{
    public const string WSchronisku = "W schronisku";
    public const string Oddane = "Oddane";

    public static readonly IReadOnlyList<string> Wszystkie = new[] { WSchronisku, Oddane };
}
