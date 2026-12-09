using Schronisko.App.Dialogi;
using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;

namespace Schronisko.App.Widoki;

/// <summary>Harmonogram karmienia i sprzątania. Wolontariusz widzi tu tylko swoje zadania (PU01).</summary>
internal sealed class ZadaniaView : WidokBazowy
{
    private readonly ZadanieSerwis _zadania;
    private readonly ZwierzeSerwis _zwierzeta;
    private readonly OsobySerwis _osoby;
    private readonly DataGridView _siatka = UiPomocnik.NowaSiatka();
    private readonly CheckBox _tylkoNiewykonane = new() { Text = "Tylko niewykonane", Checked = true, AutoSize = true, Margin = new Padding(6, 8, 6, 3) };
    private readonly Label _komunikat = new() { AutoSize = true, ForeColor = Color.DarkGreen, Margin = new Padding(12, 8, 3, 3) };

    public ZadaniaView(ZadanieSerwis zadania, ZwierzeSerwis zwierzeta, OsobySerwis osoby, ISesja sesja)
    {
        _zadania = zadania;
        _zwierzeta = zwierzeta;
        _osoby = osoby;

        var odswiez = UiPomocnik.Przycisk("Odśwież");
        var zlec = UiPomocnik.Przycisk("Zleć zadanie");
        var wykonaj = UiPomocnik.Przycisk("Oznacz jako wykonane");
        zlec.Enabled = sesja.Ma(Uprawnienie.PrzypisywanieZadan);
        wykonaj.Enabled = sesja.Ma(Uprawnienie.WykonywanieZadan);

        _siatka.Columns.AddRange(
            UiPomocnik.Kolumna("Zwierzę", nameof(Zadanie.ImieZwierzecia), waga: 70),
            UiPomocnik.Kolumna("Typ", nameof(Zadanie.Typ), waga: 70),
            UiPomocnik.Kolumna("Wolontariusz", nameof(Zadanie.Wolontariusz), waga: 100),
            UiPomocnik.Kolumna("Termin", nameof(Zadanie.TerminPlanowany), "yyyy-MM-dd HH:mm", 80),
            UiPomocnik.Kolumna("Wykonano", nameof(Zadanie.DataWykonania), "yyyy-MM-dd HH:mm", 80),
            UiPomocnik.Kolumna("Notatka", nameof(Zadanie.Notatka), waga: 140));

        odswiez.Click += async (_, _) => await OdswiezAsync();
        _tylkoNiewykonane.CheckedChanged += async (_, _) => await OdswiezAsync();
        zlec.Click += async (_, _) => await ZlecAsync();
        wykonaj.Click += async (_, _) => await WykonajAsync();
        // N13: typowa czynność w kilku kliknięciach – logowanie, dwuklik na zadaniu, Zapisz.
        _siatka.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0 && wykonaj.Enabled) await WykonajAsync();
        };

        Controls.Add(UiPomocnik.Uklad(UiPomocnik.Pasek(odswiez, _tylkoNiewykonane, zlec, wykonaj, _komunikat), _siatka));
    }

    public override Task OdswiezAsync() => UiPomocnik.BezpieczniePoAsync(this, async () =>
        _siatka.DataSource = (await _zadania.PobierzAsync(_tylkoNiewykonane.Checked)).ToList());

    private Task ZlecAsync() => UiPomocnik.BezpieczniePoAsync(this, async () =>
    {
        var zwierzeta = await _zwierzeta.PobierzAsync();
        var wolontariusze = await _osoby.PobierzWolontariuszyAsync();
        using var dialog = new ZadanieZlecDialog(_zadania, zwierzeta, wolontariusze);
        if (dialog.ShowDialog(this) == DialogResult.OK) await OdswiezAsync();
    });

    private Task WykonajAsync() => UiPomocnik.BezpieczniePoAsync(this, async () =>
    {
        if (_siatka.Zaznaczony<Zadanie>() is not { } zadanie) return;
        if (zadanie.Wykonane)
        {
            MessageBox.Show(this, "To zadanie zostało już wykonane.", UiPomocnik.Tytul);
            return;
        }
        using var dialog = new ZadanieWykonajDialog(_zadania, zadanie);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        _komunikat.Text = $"Zapisano wykonanie czynności ({DateTime.Now:HH:mm}).";
        await OdswiezAsync();
    });
}
