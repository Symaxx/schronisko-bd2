using Microsoft.Data.SqlClient;

namespace Schronisko.Data;

public interface IPolaczenieFactory
{
    Task<SqlConnection> OtworzAsync(CancellationToken ct = default);
}

public sealed class SqlPolaczenieFactory : IPolaczenieFactory
{
    private readonly string _connectionString;

    public SqlPolaczenieFactory(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Brak connection string.", nameof(connectionString));
        _connectionString = connectionString;
    }

    public async Task<SqlConnection> OtworzAsync(CancellationToken ct = default)
    {
        var polaczenie = new SqlConnection(_connectionString);
        try
        {
            await polaczenie.OpenAsync(ct);
            return polaczenie;
        }
        catch
        {
            await polaczenie.DisposeAsync();
            throw;
        }
    }
}
