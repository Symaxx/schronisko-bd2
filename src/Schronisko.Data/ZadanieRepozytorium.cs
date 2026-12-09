using System.Data;
using Microsoft.Data.SqlClient;
using Schronisko.Core.Abstrakcje;
using Schronisko.Core.Domena;

namespace Schronisko.Data;

public sealed class ZadanieRepozytorium(IPolaczenieFactory fabryka) : RepozytoriumBazowe(fabryka), IZadanieRepozytorium
{
    private const string Select = @"
        SELECT t.id_zadania, t.id_zwierzecia, z.imie AS imie_zwierzecia, t.przypisany_wolontariusz_id,
               CASE WHEN o.id_osoby IS NULL THEN NULL ELSE o.imie + N' ' + o.nazwisko END AS wolontariusz,
               t.typ_zadania, t.termin_planowany, t.data_wykonania, t.wykonal_id, t.notatka
        FROM dbo.Zadanie t
        JOIN dbo.Zwierze z ON z.id_zwierzecia = t.id_zwierzecia
        LEFT JOIN dbo.v_Osoby o ON o.id_osoby = t.przypisany_wolontariusz_id";

    public Task<IReadOnlyList<Zadanie>> PobierzAsync(FiltrZadan filtr, CancellationToken ct = default) =>
        OdczytajAsync<IReadOnlyList<Zadanie>>(async c =>
        {
            await using var cmd = new SqlCommand(Select + @"
                WHERE (@wol IS NULL OR t.przypisany_wolontariusz_id = @wol)
                  AND (@tylko = 0 OR t.data_wykonania IS NULL)
                ORDER BY t.termin_planowany, t.id_zadania", c);
            cmd.Dodaj("@wol", SqlDbType.Int, filtr.WolontariuszId);
            cmd.Dodaj("@tylko", SqlDbType.Bit, filtr.TylkoNiewykonane);
            return await CzytajAsync(cmd, ct);
        }, ct);

    public Task<Zadanie?> PobierzPoIdAsync(int id, CancellationToken ct = default) =>
        OdczytajAsync<Zadanie?>(async c =>
        {
            await using var cmd = new SqlCommand(Select + " WHERE t.id_zadania = @id", c);
            cmd.Dodaj("@id", SqlDbType.Int, id);
            return (await CzytajAsync(cmd, ct)).FirstOrDefault();
        }, ct);

    public Task<int> DodajAsync(NoweZadanie z, int idAktora, CancellationToken ct = default) =>
        WTransakcjiAsync(async (c, tx) =>
        {
            await using var cmd = new SqlCommand(@"
                INSERT INTO dbo.Zadanie (id_zwierzecia, przypisany_wolontariusz_id, typ_zadania, termin_planowany, notatka)
                OUTPUT INSERTED.id_zadania
                VALUES (@zwierze, @wol, @typ, @termin, @notatka)", c, tx);
            cmd.Dodaj("@zwierze", SqlDbType.Int, z.IdZwierzecia);
            cmd.Dodaj("@wol", SqlDbType.Int, z.PrzypisanyWolontariuszId);
            cmd.Dodaj("@typ", SqlDbType.NVarChar, z.Typ.ToString(), 20);
            cmd.Dodaj("@termin", SqlDbType.DateTime2, z.TerminPlanowany);
            cmd.Dodaj("@notatka", SqlDbType.NVarChar, z.Notatka, 500);
            var id = (int)(await cmd.ExecuteScalarAsync(ct))!;
            await Audyt.ZapiszAsync(c, tx, idAktora, "Zadanie", id, "INSERT", ct);
            return id;
        }, ct);

    public Task<bool> OznaczJakoWykonaneAsync(int id, int idWykonawcy, DateTime kiedy, string? notatka,
        CancellationToken ct = default) =>
        WTransakcjiAsync(async (c, tx) =>
        {
            await using var cmd = new SqlCommand(@"
                UPDATE dbo.Zadanie
                SET data_wykonania = @kiedy, wykonal_id = @kto, notatka = COALESCE(@notatka, notatka)
                WHERE id_zadania = @id AND data_wykonania IS NULL", c, tx);
            cmd.Dodaj("@kiedy", SqlDbType.DateTime2, kiedy);
            cmd.Dodaj("@kto", SqlDbType.Int, idWykonawcy);
            cmd.Dodaj("@notatka", SqlDbType.NVarChar, notatka, 500);
            cmd.Dodaj("@id", SqlDbType.Int, id);
            if (await cmd.ExecuteNonQueryAsync(ct) == 0) return false;
            await Audyt.ZapiszAsync(c, tx, idWykonawcy, "Zadanie", id, "UPDATE", ct);
            return true;
        }, ct);

    private static async Task<List<Zadanie>> CzytajAsync(SqlCommand cmd, CancellationToken ct)
    {
        var lista = new List<Zadanie>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            lista.Add(new Zadanie(
                r.Liczba("id_zadania"), r.Liczba("id_zwierzecia"), r.Tekst("imie_zwierzecia")!,
                r.LiczbaOpc("przypisany_wolontariusz_id"), r.Tekst("wolontariusz"),
                Enum.Parse<TypZadania>(r.Tekst("typ_zadania")!), r.Data("termin_planowany"),
                r.DataOpc("data_wykonania"), r.LiczbaOpc("wykonal_id"), r.Tekst("notatka")));
        return lista;
    }
}
