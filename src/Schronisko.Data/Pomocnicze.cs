using System.Data;
using Microsoft.Data.SqlClient;
using Schronisko.Core.Domena;

namespace Schronisko.Data;

internal static class SqlRozszerzenia
{
    /// <param name="rozmiar">0 = bez rozmiaru, -1 = MAX.</param>
    public static void Dodaj(this SqlCommand cmd, string nazwa, SqlDbType typ, object? wartosc, int rozmiar = 0)
    {
        var p = rozmiar != 0 ? cmd.Parameters.Add(nazwa, typ, rozmiar) : cmd.Parameters.Add(nazwa, typ);
        p.Value = wartosc ?? DBNull.Value;
    }

    public static object? DoSql(this DateOnly? d) => d?.ToDateTime(TimeOnly.MinValue);

    public static string? Tekst(this SqlDataReader r, string kolumna)
    {
        var i = r.GetOrdinal(kolumna);
        return r.IsDBNull(i) ? null : r.GetString(i);
    }

    public static int Liczba(this SqlDataReader r, string kolumna) => r.GetInt32(r.GetOrdinal(kolumna));

    public static int? LiczbaOpc(this SqlDataReader r, string kolumna)
    {
        var i = r.GetOrdinal(kolumna);
        return r.IsDBNull(i) ? null : r.GetInt32(i);
    }

    public static bool Flaga(this SqlDataReader r, string kolumna) => r.GetBoolean(r.GetOrdinal(kolumna));

    public static decimal Dziesietna(this SqlDataReader r, string kolumna) => r.GetDecimal(r.GetOrdinal(kolumna));

    public static DateTime Data(this SqlDataReader r, string kolumna) => r.GetDateTime(r.GetOrdinal(kolumna));

    public static DateTime? DataOpc(this SqlDataReader r, string kolumna)
    {
        var i = r.GetOrdinal(kolumna);
        return r.IsDBNull(i) ? null : r.GetDateTime(i);
    }
}

/// <summary>Zamienia błędy SQL Server na wyjątki domenowe zrozumiałe dla warstw wyższych.</summary>
internal static class TlumaczBledow
{
    public static Exception Przetlumacz(SqlException ex) => ex.Number switch
    {
        547 => new KonfliktDanychException(
            "Operacja narusza ograniczenia lub powiązania danych (np. rekord jest używany w innych tabelach).", ex),
        2601 or 2627 => new KonfliktDanychException("Taki rekord już istnieje.", ex),
        52001 => new BrakUprawnienException(ex.Message, ex),
        52002 => new NieZnalezionoException(ex.Message, ex),
        52003 or 52005 => new WalidacjaException(ex.Message),
        52004 => new KonfliktDanychException(ex.Message, ex),
        _ => new BladBazyDanychException("Błąd bazy danych. Sprawdź połączenie z serwerem i spróbuj ponownie.", ex)
    };
}

internal static class Like
{
    /// <summary>Buduje wzorzec "zawiera" dla LIKE ... ESCAPE '\' z zabezpieczeniem znaków specjalnych.</summary>
    public static string? Wzorzec(string? fraza)
    {
        if (string.IsNullOrWhiteSpace(fraza)) return null;
        var e = fraza.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[");
        return $"%{e}%";
    }
}

internal static class Audyt
{
    public static async Task ZapiszAsync(SqlConnection c, SqlTransaction tx, int idOsoby, string tabela,
        int rekordId, string typZmiany, CancellationToken ct)
    {
        await using var cmd = new SqlCommand(
            "INSERT INTO dbo.DziennikZdarzen (id_osoby, tabela, rekord_id, typ_zmiany) VALUES (@o, @t, @r, @z)", c, tx);
        cmd.Dodaj("@o", SqlDbType.Int, idOsoby);
        cmd.Dodaj("@t", SqlDbType.NVarChar, tabela, 100);
        cmd.Dodaj("@r", SqlDbType.NVarChar, rekordId.ToString(), 100);
        cmd.Dodaj("@z", SqlDbType.NVarChar, typZmiany, 20);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}

public abstract class RepozytoriumBazowe(IPolaczenieFactory fabryka)
{
    protected async Task<T> OdczytajAsync<T>(Func<SqlConnection, Task<T>> praca, CancellationToken ct)
    {
        try
        {
            await using var c = await fabryka.OtworzAsync(ct);
            return await praca(c);
        }
        catch (SqlException ex)
        {
            throw TlumaczBledow.Przetlumacz(ex);
        }
    }

    /// <summary>Wykonuje pracę w transakcji; wyjątek = automatyczny ROLLBACK.</summary>
    protected async Task<T> WTransakcjiAsync<T>(Func<SqlConnection, SqlTransaction, Task<T>> praca, CancellationToken ct)
    {
        try
        {
            await using var c = await fabryka.OtworzAsync(ct);
            await using var tx = (SqlTransaction)await c.BeginTransactionAsync(ct);
            var wynik = await praca(c, tx);
            await tx.CommitAsync(ct);
            return wynik;
        }
        catch (SqlException ex)
        {
            throw TlumaczBledow.Przetlumacz(ex);
        }
    }
}
