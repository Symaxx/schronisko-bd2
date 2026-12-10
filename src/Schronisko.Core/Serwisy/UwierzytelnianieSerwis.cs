using Schronisko.Core.Abstrakcje;
using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;

namespace Schronisko.Core.Serwisy;

/// <summary>Logowanie kodem karty. Po 5 błędnych próbach terminal blokuje się na 30 s.</summary>
public sealed class UwierzytelnianieSerwis(
    IOsobaRepozytorium osoby, IHaszerKodu haszer, ISesja sesja, IZegar zegar)
{
    public const int MaksymalnaLiczbaProb = 5;
    public static readonly TimeSpan CzasBlokady = TimeSpan.FromSeconds(30);

    private int _nieudaneProby;
    private DateTime? _zablokowanyDo;

    public async Task<Uzytkownik> ZalogujAsync(string? kod, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(kod))
            throw new WalidacjaException("Podaj kod karty.");

        var teraz = zegar.Teraz;
        if (_zablokowanyDo is { } koniec && teraz < koniec)
        {
            var sekundy = (int)Math.Ceiling((koniec - teraz).TotalSeconds);
            throw new NieudaneLogowanieException($"Zbyt wiele nieudanych prób. Spróbuj ponownie za {sekundy} s.");
        }

        var uzytkownik = await osoby.ZnajdzPoHashuAsync(haszer.Zahaszuj(kod), ct);
        if (uzytkownik is null)
        {
            if (++_nieudaneProby >= MaksymalnaLiczbaProb)
            {
                _zablokowanyDo = teraz + CzasBlokady;
                _nieudaneProby = 0;
            }
            throw new NieudaneLogowanieException("Nieprawidłowy kod karty lub konto nieaktywne.");
        }

        _nieudaneProby = 0;
        _zablokowanyDo = null;
        sesja.Zaloguj(uzytkownik);
        return uzytkownik;
    }

    public void Wyloguj() => sesja.Wyloguj();
}
