using MySqlConnector;
using OtelRezervasyon.API.Controllers;

namespace OtelRezervasyon.API.Repositories;

public class MisafirGisheRepository
{
    private readonly IDbConnectionFactory _db;

    public MisafirGisheRepository(IDbConnectionFactory db) => _db = db;

    public async Task<int> CreateMisafirAsync(GisheMisafirRequest req)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            INSERT INTO Misafir (Ad, Soyad, KimlikNo, Telefon, Eposta, DogumTarihi)
            VALUES (@Ad, @Soyad, @KimlikNo, @Telefon, @Eposta, @DogumTarihi);
            SELECT LAST_INSERT_ID();
            """, conn);
        cmd.Parameters.AddWithValue("@Ad", req.Ad.Trim());
        cmd.Parameters.AddWithValue("@Soyad", req.Soyad.Trim());
        cmd.Parameters.AddWithValue("@KimlikNo", req.KimlikNo.Trim());
        cmd.Parameters.AddWithValue("@Telefon", (object?)req.Telefon?.Trim() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Eposta", req.Eposta.Trim());
        cmd.Parameters.AddWithValue("@DogumTarihi", (object?)req.DogumTarihi?.Date ?? DBNull.Value);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }
}
