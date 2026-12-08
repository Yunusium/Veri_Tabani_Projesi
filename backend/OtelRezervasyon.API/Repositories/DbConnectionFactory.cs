using System.Data;
using MySqlConnector;

namespace OtelRezervasyon.API.Repositories;

public interface IDbConnectionFactory
{
    Task<MySqlConnection> CreateOpenConnectionAsync();
}

public class MySqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public MySqlConnectionFactory(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection bağlantı dizesi bulunamadı.");
    }

    public async Task<MySqlConnection> CreateOpenConnectionAsync()
    {
        var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();
        return conn;
    }
}

internal static class DbReaderExtensions
{
    public static string? GetNullableString(this IDataRecord r, string col)
    {
        var idx = r.GetOrdinal(col);
        return r.IsDBNull(idx) ? null : r.GetString(idx);
    }

    public static int? GetNullableInt32(this IDataRecord r, string col)
    {
        var idx = r.GetOrdinal(col);
        return r.IsDBNull(idx) ? null : r.GetInt32(idx);
    }

    public static DateTime? GetNullableDateTime(this IDataRecord r, string col)
    {
        var idx = r.GetOrdinal(col);
        return r.IsDBNull(idx) ? null : r.GetDateTime(idx);
    }
}
