using System.Data;
using Microsoft.Data.SqlClient;
using Schronisko.Core.Abstrakcje;
using Schronisko.Core.Domena;

namespace Schronisko.Data;

public sealed class ZwierzeRepozytorium(IPolaczenieFactory fabryka) : RepozytoriumBazowe(fabryka), IZwierzeRepozytorium
{
    private const string Kolumny =
        "id_zwierzecia, imie, gatunek, rasa, data_przyjecia, data_oddania, status, stan_zdrowia, notatki_opieki";

    public Task<IReadOnlyList<Zwierze>> PobierzAsync(FiltrZwierzat filtr, CancellationToken ct = default) =>
        OdczytajAsync<IReadOnlyList<Zwierze>>(async c =>
        {
            await using var cmd = new SqlCommand($@"
                SELECT {Kolumny}
                FROM dbo.Zwierze
                WHERE (@gatunek IS NULL OR gatunek = @gatunek)
                  AND (@fraza IS NULL OR imie LIKE @fraza ESCAPE '\' OR rasa LIKE @fraza ESCAPE '\')
                ORDER BY imie, id_zwierzecia", c);
            cmd.Dodaj("@gatunek", SqlDbType.NVarChar, filtr.Gatunek?.ToString(), 30);
            cmd.Dodaj("@fraza", SqlDbType.NVarChar, Like.Wzorzec(filtr.Fraza), 120);

            var lista = new List<Zwierze>();
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) lista.Add(Mapuj(r));
            return lista;
        }, ct);

    public Task<Zwierze?> PobierzPoIdAsync(int id, CancellationToken ct = default) =>
        OdczytajAsync<Zwierze?>(async c =>
        {
            await using var cmd = new SqlCommand($"SELECT {Kolumny} FROM dbo.Zwierze WHERE id_zwierzecia = @id", c);
            cmd.Dodaj("@id", SqlDbType.Int, id);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            return await r.ReadAsync(ct) ? Mapuj(r) : null;
        }, ct);

    public Task<int> DodajAsync(DaneZwierzecia d, int idAktora, CancellationToken ct = default) =>
        WTransakcjiAsync(async (c, tx) =>
        {
            await using var cmd = new SqlCommand(@"
                INSERT INTO dbo.Zwierze (imie, gatunek, rasa, data_przyjecia, data_oddania, status, stan_zdrowia, notatki_opieki)
                OUTPUT INSERTED.id_zwierzecia
                VALUES (@imie, @gatunek, @rasa, @przyjecie, @oddanie, @status, @stan, @notatki)", c, tx);
            DodajParametry(cmd, d);
            var id = (int)(await cmd.ExecuteScalarAsync(ct))!;
            await Audyt.ZapiszAsync(c, tx, idAktora, "Zwierze", id, "INSERT", ct);
            return id;
        }, ct);

    public Task ZmienAsync(int id, DaneZwierzecia d, int idAktora, CancellationToken ct = default) =>
        WTransakcjiAsync(async (c, tx) =>
        {
            await using var cmd = new SqlCommand(@"
                UPDATE dbo.Zwierze
                SET imie = @imie, gatunek = @gatunek, rasa = @rasa, data_przyjecia = @przyjecie,
                    data_oddania = @oddanie, status = @status, stan_zdrowia = @stan, notatki_opieki = @notatki
                WHERE id_zwierzecia = @id", c, tx);
            DodajParametry(cmd, d);
            cmd.Dodaj("@id", SqlDbType.Int, id);
            if (await cmd.ExecuteNonQueryAsync(ct) == 0)
                throw new NieZnalezionoException("Nie znaleziono zwierzęcia.");
            await Audyt.ZapiszAsync(c, tx, idAktora, "Zwierze", id, "UPDATE", ct);
            return true;
        }, ct);

    private static void DodajParametry(SqlCommand cmd, DaneZwierzecia d)
    {
        cmd.Dodaj("@imie", SqlDbType.NVarChar, d.Imie, 50);
        cmd.Dodaj("@gatunek", SqlDbType.NVarChar, d.Gatunek.ToString(), 30);
        cmd.Dodaj("@rasa", SqlDbType.NVarChar, d.Rasa, 50);
        cmd.Dodaj("@przyjecie", SqlDbType.Date, d.DataPrzyjecia.ToDateTime(TimeOnly.MinValue));
        cmd.Dodaj("@oddanie", SqlDbType.Date, d.DataOddania.DoSql());
        cmd.Dodaj("@status", SqlDbType.NVarChar, d.Status, 30);
        cmd.Dodaj("@stan", SqlDbType.NVarChar, d.StanZdrowia, 100);
        cmd.Dodaj("@notatki", SqlDbType.NVarChar, d.NotatkiOpieki, -1);
    }

    private static Zwierze Mapuj(SqlDataReader r) => new(
        r.Liczba("id_zwierzecia"),
        r.Tekst("imie")!,
        Enum.Parse<Gatunek>(r.Tekst("gatunek")!),
        r.Tekst("rasa"),
        DateOnly.FromDateTime(r.Data("data_przyjecia")),
        r.DataOpc("data_oddania") is { } oddanie ? DateOnly.FromDateTime(oddanie) : null,
        r.Tekst("status")!,
        r.Tekst("stan_zdrowia"),
        r.Tekst("notatki_opieki"));
}
