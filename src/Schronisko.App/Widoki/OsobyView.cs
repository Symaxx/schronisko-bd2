using Schronisko.App.Dialogi;
using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;

namespace Schronisko.App.Widoki;

/// <summary>Panel kierownika: przyjmowanie, edycja, zwolnienie i anonimizacja pracowników oraz wolontariuszy.</summary>
internal sealed class OsobyView : WidokBazowy
{
    private readonly OsobySerwis _serwis;
    private readonly DataGridView _siatka = UiPomocnik.NowaSiatka();

    public OsobyView(OsobySerwis serwis)
    {
        _serwis = serwis;

        var odswiez = UiPomocnik.Przycisk("Odśwież");
        var przyjmij = UiPomocnik.Przycisk("Przyjmij osobę");
        var edytuj = UiPomocnik.Przycisk("Edytuj");
        var zwolnij = UiPomocnik.Przycisk("Zwolnij");
        var przywroc = UiPomocnik.Przycisk("Przywróć");
        var anonimizuj = UiPomocnik.Przycisk("Anonimizuj (RODO)");

        _siatka.Columns.AddRange(
            UiPomocnik.Kolumna("Imię", nameof(OsobaInfo.Imie)),
            UiPomocnik.Kolumna("Nazwisko", nameof(OsobaInfo.Nazwisko)),
            UiPomocnik.Kolumna("Rola", nameof(OsobaInfo.Rola), waga: 70),
            UiPomocnik.Kolumna("Kontakt", nameof(OsobaInfo.Kontakt), waga: 140),
            UiPomocnik.KolumnaFlagi("Aktywna", nameof(OsobaInfo.CzyAktywna)),
            UiPomocnik.KolumnaFlagi("Zanonimizowana", nameof(OsobaInfo.CzyZanonimizowany), 70));

        odswiez.Click += async (_, _) => await OdswiezAsync();
        przyjmij.Click += async (_, _) => await EdytujAsync(null);
        edytuj.Click += async (_, _) => await EdytujAsync(_siatka.Zaznaczony<OsobaInfo>());
        zwolnij.Click += async (_, _) => await ZmienAktywnoscAsync(aktywna: false);
        przywroc.Click += async (_, _) => await ZmienAktywnoscAsync(aktywna: true);
        anonimizuj.Click += async (_, _) => await AnonimizujAsync();

        Controls.Add(UiPomocnik.Uklad(UiPomocnik.Pasek(odswiez, przyjmij, edytuj, zwolnij, przywroc, anonimizuj), _siatka));
    }

    public override Task OdswiezAsync() => UiPomocnik.BezpieczniePoAsync(this, async () =>
        _siatka.DataSource = (await _serwis.PobierzWszystkieAsync()).ToList());

    private Task EdytujAsync(OsobaInfo? osoba) => UiPomocnik.BezpieczniePoAsync(this, async () =>
    {
        if (osoba is not null && !MoznaZmieniac(osoba)) return;
        using var dialog = new OsobaDialog(_serwis, osoba);
        if (dialog.ShowDialog(this) == DialogResult.OK) await OdswiezAsync();
    });

    private Task ZmienAktywnoscAsync(bool aktywna) => UiPomocnik.BezpieczniePoAsync(this, async () =>
    {
        if (_siatka.Zaznaczony<OsobaInfo>() is not { } osoba || !MoznaZmieniac(osoba)) return;

        var pytanie = aktywna
            ? $"Przywrócić konto osoby „{osoba.PelneNazwisko}”?"
            : $"Zwolnić osobę „{osoba.PelneNazwisko}”?\nKonto zostanie dezaktywowane, a historia pozostanie.";
        if (!UiPomocnik.Potwierdz(this, pytanie)) return;

        await _serwis.UstawAktywnoscAsync(osoba.Id, aktywna);
        await OdswiezAsync();
    });

    private Task AnonimizujAsync() => UiPomocnik.BezpieczniePoAsync(this, async () =>
    {
        if (_siatka.Zaznaczony<OsobaInfo>() is not { } osoba) return;
        if (osoba.CzyZanonimizowany)
        {
            MessageBox.Show(this, "Ta osoba jest już zanonimizowana.", UiPomocnik.Tytul);
            return;
        }
        var pytanie = $"Zanonimizować dane osoby „{osoba.PelneNazwisko}”?\n" +
                      "Imię, nazwisko i kontakt zostaną nieodwracalnie usunięte, a konto dezaktywowane.\n" +
                      "Historia zadań i wizyt pozostanie.";
        if (!UiPomocnik.Potwierdz(this, pytanie)) return;

        await _serwis.AnonimizujAsync(osoba.Id);
        await OdswiezAsync();
    });

    private bool MoznaZmieniac(OsobaInfo osoba)
    {
        if (osoba.Rola == Rola.Kierownik)
        {
            MessageBox.Show(this, "Konta kierownika nie można zmieniać w tym panelu.", UiPomocnik.Tytul);
            return false;
        }
        if (osoba.CzyZanonimizowany)
        {
            MessageBox.Show(this, "Konto zanonimizowane jest tylko do odczytu.", UiPomocnik.Tytul);
            return false;
        }
        return true;
    }
}
