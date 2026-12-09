using Schronisko.Core.Domena;

namespace Schronisko.Core.Serwisy;

internal static class Tekst
{
    public static string? Normalizuj(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}

/// <summary>Zbiera wszystkie błędy walidacji, aby użytkownik zobaczył je naraz.</summary>
internal sealed class Walidator
{
    private readonly List<string> _bledy = [];

    public Walidator Wymagany(string? wartosc, string pole, int max)
    {
        if (string.IsNullOrWhiteSpace(wartosc)) _bledy.Add($"Pole „{pole}” jest wymagane.");
        else if (wartosc.Trim().Length > max) _bledy.Add($"Pole „{pole}” może mieć maksymalnie {max} znaków.");
        return this;
    }

    public Walidator Opcjonalny(string? wartosc, string pole, int max)
    {
        if (wartosc is not null && wartosc.Trim().Length > max)
            _bledy.Add($"Pole „{pole}” może mieć maksymalnie {max} znaków.");
        return this;
    }

    public Walidator Warunek(bool spelniony, string komunikat)
    {
        if (!spelniony) _bledy.Add(komunikat);
        return this;
    }

    public void RzucJesliBledy()
    {
        if (_bledy.Count > 0) throw new WalidacjaException(_bledy);
    }
}
