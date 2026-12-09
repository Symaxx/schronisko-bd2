using System.Data;
using Microsoft.Data.SqlClient;
using Schronisko.Core.Abstrakcje;
using Schronisko.Core.Domena;

namespace Schronisko.Data;

public sealed class ZasobRepozytorium(IPolaczenieFactory fabryka) : RepozytoriumBazowe(fabryka), IZasobRepozytorium
{
    public Task<IReadOnlyList<Zasob>> PobierzAsync(FiltrZasobow filtr, CancellationToken ct = default) =>
        OdczytajAsync<IReadOnlyList<Zasob>>(async c =>
        {
            await using var cmd = new SqlCommand(@"
                SELECT id_zasobu, nazwa, kategoria, ilosc, jednostka
                FROM dbo.Zasob
                WHERE (@kategoria IS NULL OR kategoria = @kategoria)
                  AND (@fraza IS NULL OR nazwa LIKE @fraza ESCAPE '\')
                ORDER BY kategoria, nazwa, id_zasobu", c);
            cmd.Dodaj("@kategoria", SqlDbType.NVarChar, filtr.Kategoria?.ToString(), 50);
            cmd.Dodaj("@fraza", SqlDbType.NVarChar, Like.Wzorzec(filtr.Fraza), 170);

            var lista = new List<Zasob>();
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
                lista.Add(new Zasob(r.Liczba("id_zasobu"), r.Tekst("nazwa")!,
                    Enum.Parse<KategoriaZasobu>(r.Tekst("kategoria")!), r.Dziesietna("ilosc"), r.Tekst("jednostka")!));
            return lista;
        }, ct);

    public Task<int> DodajAsync(DaneZasobu d, int idAktora, CancellationToken ct = default) =>
        WTransakcjiAsync(async (c, tx) =>
        {
            await using var cmd = new SqlCommand(@"
                INSERT INTO dbo.Zasob (nazwa, kategoria, ilosc, jednostka)
                OUTPUT INSERTED.id_zasobu
                VALUES (@nazwa, @kategoria, @ilosc, @jednostka)", c, tx);
            DodajParametry(cmd, d);
            var id = (int)(await cmd.ExecuteScalarAsync(ct))!;
            await Audyt.ZapiszAsync(c, tx, idAktora, "Zasob", id, "INSERT", ct);
            return id;
        }, ct);

    public Task ZmienAsync(int id, DaneZasobu d, int idAktora, CancellationToken ct = default) =>
        WTransakcjiAsync(async (c, tx) =>
        {
            await using var cmd = new SqlCommand(@"
                UPDATE dbo.Zasob
                SET nazwa = @nazwa, kategoria = @kategoria, ilosc = @ilosc, jednostka = @jednostka
                WHERE id_zasobu = @id", c, tx);
            DodajParametry(cmd, d);
            cmd.Dodaj("@id", SqlDbType.Int, id);
            if (await cmd.ExecuteNonQueryAsync(ct) == 0)
                throw new NieZnalezionoException("Nie znaleziono zasobu.");
            await Audyt.ZapiszAsync(c, tx, idAktora, "Zasob", id, "UPDATE", ct);
            return true;
        }, ct);

    private static void DodajParametry(SqlCommand cmd, DaneZasobu d)
    {
        cmd.Dodaj("@nazwa", SqlDbType.NVarChar, d.Nazwa, 150);
        cmd.Dodaj("@kategoria", SqlDbType.NVarChar, d.Kategoria.ToString(), 50);
        var ilosc = cmd.Parameters.Add("@ilosc", SqlDbType.Decimal);
        ilosc.Precision = 10;
        ilosc.Scale = 2;
        ilosc.Value = d.Ilosc;
        cmd.Dodaj("@jednostka", SqlDbType.NVarChar, d.Jednostka, 20);
    }
}
