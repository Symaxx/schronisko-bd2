using Schronisko.Core.Abstrakcje;
using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;

namespace Schronisko.Core.Serwisy;

/// <summary>Przyjęcie i oddanie zwierzęcia, edycja kartoteki, wyszukiwanie.</summary>
public sealed class ZwierzeSerwis(IZwierzeRepozytorium repo, ISesja sesja, IZegar zegar)
{
    public async Task<IReadOnlyList<Zwierze>> PobierzAsync(FiltrZwierzat? filtr = null, CancellationToken ct = default)
    {
        sesja.Wymagaj(Uprawnienie.PrzegladZwierzat);
        return await repo.PobierzAsync(filtr ?? new FiltrZwierzat(), ct);
    }

    public async Task<int> PrzyjmijAsync(DaneZwierzecia dane, CancellationToken ct = default)
    {
        var uzytkownik = sesja.Wymagaj(Uprawnienie.EdycjaZwierzat);
        var d = Normalizuj(dane);
        Waliduj(d, nowe: true);
        return await repo.DodajAsync(d, uzytkownik.Id, ct);
    }

    public async Task ZmienAsync(int id, DaneZwierzecia dane, CancellationToken ct = default)
    {
        var uzytkownik = sesja.Wymagaj(Uprawnienie.EdycjaZwierzat);
        var d = Normalizuj(dane);
        Waliduj(d, nowe: false);
        await repo.ZmienAsync(id, d, uzytkownik.Id, ct);
    }

    /// <summary>Rejestruje oddanie (adopcję / odbiór) zwierzęcia. Historia zostaje w bazie.</summary>
    public async Task ZarejestrujOddanieAsync(int id, DateOnly dataOddania, CancellationToken ct = default)
    {
        var uzytkownik = sesja.Wymagaj(Uprawnienie.EdycjaZwierzat);
        var zwierze = await repo.PobierzPoIdAsync(id, ct)
                      ?? throw new NieZnalezionoException("Nie znaleziono zwierzęcia.");

        if (zwierze.Status == StatusZwierzecia.Oddane)
            throw new KonfliktDanychException("To zwierzę zostało już oddane.");

        new Walidator()
            .Warunek(dataOddania >= zwierze.DataPrzyjecia, "Data oddania nie może być wcześniejsza niż data przyjęcia.")
            .Warunek(dataOddania <= zegar.Dzisiaj, "Data oddania nie może być z przyszłości.")
            .RzucJesliBledy();

        var dane = zwierze.ToDane() with { Status = StatusZwierzecia.Oddane, DataOddania = dataOddania };
        await repo.ZmienAsync(id, dane, uzytkownik.Id, ct);
    }

    private static DaneZwierzecia Normalizuj(DaneZwierzecia d) => d with
    {
        Imie = d.Imie?.Trim() ?? string.Empty,
        Rasa = Tekst.Normalizuj(d.Rasa),
        StanZdrowia = Tekst.Normalizuj(d.StanZdrowia),
        NotatkiOpieki = Tekst.Normalizuj(d.NotatkiOpieki),
        Status = d.Status?.Trim() ?? string.Empty
    };

    private void Waliduj(DaneZwierzecia d, bool nowe)
    {
        var dzisiaj = zegar.Dzisiaj;
        var w = new Walidator()
            .Wymagany(d.Imie, "Imię", 50)
            .Opcjonalny(d.Rasa, "Rasa", 50)
            .Opcjonalny(d.StanZdrowia, "Stan zdrowia", 100)
            .Warunek(Enum.IsDefined(d.Gatunek), "Nieprawidłowy gatunek.")
            .Warunek(d.DataPrzyjecia <= dzisiaj, "Data przyjęcia nie może być z przyszłości.")
            .Warunek(StatusZwierzecia.Wszystkie.Contains(d.Status), "Nieprawidłowy status zwierzęcia.");

        if (d.Status == StatusZwierzecia.Oddane)
            w.Warunek(d.DataOddania is { } o && o >= d.DataPrzyjecia && o <= dzisiaj,
                "Dla statusu „Oddane” podaj datę oddania (nie wcześniejszą niż przyjęcie i nie z przyszłości).");
        else
            w.Warunek(d.DataOddania is null, "Data oddania jest dozwolona tylko dla statusu „Oddane”.");

        if (nowe)
            w.Warunek(d.Status == StatusZwierzecia.WSchronisku,
                $"Nowo przyjęte zwierzę musi mieć status „{StatusZwierzecia.WSchronisku}”.");

        w.RzucJesliBledy();
    }
}
