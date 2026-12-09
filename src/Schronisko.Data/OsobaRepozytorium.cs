using System.Data;
using Microsoft.Data.SqlClient;
using Schronisko.Core.Abstrakcje;
using Schronisko.Core.Domena;

namespace Schronisko.Data;

/// <summary>Zmiany danych osób idą wyłącznie przez procedury składowane (patrz sql/app.sql).</summary>
public sealed class OsobaRepozytorium(IPolaczenieFactory fabryka) : RepozytoriumBazowe(fabryka), IOsobaRepozytorium
{
    public Task<Uzytkownik?> ZnajdzPoHashuAsync(string hashKodu, CancellationToken ct = default) =>
        OdczytajAsync<Uzytkownik?>(async c =>
        {
            await using var cmd = Procedura(c, null, "dbo.usp_Zaloguj");
            cmd.Dodaj("@kod_hash", SqlDbType.NVarChar, hashKodu, 256);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) return null;
            return new Uzytkownik(r.Liczba("id_osoby"), r.Tekst("imie")!, r.Tekst("nazwisko")!,
                Enum.Parse<Rola>(r.Tekst("rola")!));
        }, ct);

    public Task<IReadOnlyList<OsobaInfo>> PobierzWszystkieAsync(CancellationToken ct = default) =>
        OdczytajAsync(async c =>
        {
            await using var cmd = new SqlCommand(@"
                SELECT id_osoby, imie, nazwisko, rola, kontakt, czy_aktywna, czy_zanonimizowany
                FROM dbo.v_Osoby
                ORDER BY nazwisko, imie, id_osoby", c);
            return await CzytajAsync(cmd, ct);
        }, ct);

    // Celowo bez kolumny kontakt – pracownik nie ma wglądu w dane kontaktowe (N09).
    public Task<IReadOnlyList<OsobaInfo>> PobierzAktywnychWolontariuszyAsync(CancellationToken ct = default) =>
        OdczytajAsync(async c =>
        {
            await using var cmd = new SqlCommand(@"
                SELECT id_osoby, imie, nazwisko, rola, CAST(NULL AS NVARCHAR(200)) AS kontakt,
                       czy_aktywna, czy_zanonimizowany
                FROM dbo.v_Osoby
                WHERE rola = N'Wolontariusz' AND czy_aktywna = 1
                ORDER BY nazwisko, imie, id_osoby", c);
            return await CzytajAsync(cmd, ct);
        }, ct);

    public Task<int> DodajAsync(DaneOsoby d, string hashKodu, int idAktora, CancellationToken ct = default) =>
        WTransakcjiAsync(async (c, tx) =>
        {
            await using var cmd = Procedura(c, tx, "dbo.usp_DodajOsobe");
            DodajParametryOsoby(cmd, d);
            cmd.Dodaj("@kod_hash", SqlDbType.NVarChar, hashKodu, 256);
            cmd.Dodaj("@id_aktora", SqlDbType.Int, idAktora);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
        }, ct);

    public Task ZmienAsync(int id, DaneOsoby d, int idAktora, CancellationToken ct = default) =>
        WTransakcjiAsync(async (c, tx) =>
        {
            await using var cmd = Procedura(c, tx, "dbo.usp_ZmienOsobe");
            cmd.Dodaj("@id_osoby", SqlDbType.Int, id);
            DodajParametryOsoby(cmd, d);
            cmd.Dodaj("@id_aktora", SqlDbType.Int, idAktora);
            await cmd.ExecuteNonQueryAsync(ct);
            return true;
        }, ct);

    public Task UstawAktywnoscAsync(int id, bool aktywna, int idAktora, CancellationToken ct = default) =>
        WTransakcjiAsync(async (c, tx) =>
        {
            await using var cmd = Procedura(c, tx, "dbo.usp_UstawAktywnoscOsoby");
            cmd.Dodaj("@id_osoby", SqlDbType.Int, id);
            cmd.Dodaj("@aktywna", SqlDbType.Bit, aktywna);
            cmd.Dodaj("@id_aktora", SqlDbType.Int, idAktora);
            await cmd.ExecuteNonQueryAsync(ct);
            return true;
        }, ct);

    public Task AnonimizujAsync(int id, int idAktora, CancellationToken ct = default) =>
        WTransakcjiAsync(async (c, tx) =>
        {
            await using var cmd = Procedura(c, tx, "dbo.usp_AnonimizujOsobe");
            cmd.Dodaj("@id_osoby", SqlDbType.Int, id);
            cmd.Dodaj("@id_aktora", SqlDbType.Int, idAktora);
            await cmd.ExecuteNonQueryAsync(ct);
            return true;
        }, ct);

    private static SqlCommand Procedura(SqlConnection c, SqlTransaction? tx, string nazwa) =>
        new(nazwa, c, tx) { CommandType = CommandType.StoredProcedure };

    private static void DodajParametryOsoby(SqlCommand cmd, DaneOsoby d)
    {
        cmd.Dodaj("@imie", SqlDbType.NVarChar, d.Imie, 100);
        cmd.Dodaj("@nazwisko", SqlDbType.NVarChar, d.Nazwisko, 100);
        cmd.Dodaj("@rola", SqlDbType.NVarChar, d.Rola.ToString(), 20);
        cmd.Dodaj("@kontakt", SqlDbType.NVarChar, d.Kontakt, 200);
    }

    private static async Task<IReadOnlyList<OsobaInfo>> CzytajAsync(SqlCommand cmd, CancellationToken ct)
    {
        var lista = new List<OsobaInfo>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            lista.Add(new OsobaInfo(r.Liczba("id_osoby"), r.Tekst("imie")!, r.Tekst("nazwisko")!,
                Enum.Parse<Rola>(r.Tekst("rola")!), r.Tekst("kontakt"),
                r.Flaga("czy_aktywna"), r.Flaga("czy_zanonimizowany")));
        return lista;
    }
}
