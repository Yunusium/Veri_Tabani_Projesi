using MySqlConnector;
using OtelRezervasyon.API.DTOs;
using OtelRezervasyon.API.Entities;

namespace OtelRezervasyon.API.Repositories;

public class AuthRepository
{
    private readonly IDbConnectionFactory _db;

    public AuthRepository(IDbConnectionFactory db) => _db = db;

    public async Task<(Kullanici? User, string? AdSoyad)> GetByKullaniciAdiAsync(string kullaniciAdi)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        const string sql = """
            SELECT k.KullaniciID, k.MisafirID, k.PersonelID, k.KullaniciAdi, k.SifreHash, k.Rol,
                   COALESCE(CONCAT(m.Ad, ' ', m.Soyad), CONCAT(p.Ad, ' ', p.Soyad)) AS AdSoyad
            FROM Kullanici k
            LEFT JOIN Misafir m ON m.MisafirID = k.MisafirID
            LEFT JOIN Personel p ON p.PersonelID = k.PersonelID
            WHERE k.KullaniciAdi = @KullaniciAdi
            LIMIT 1;
            """;

        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@KullaniciAdi", kullaniciAdi);
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return (null, null);

        var user = new Kullanici
        {
            KullaniciID = r.GetInt32("KullaniciID"),
            MisafirID = r.GetNullableInt32("MisafirID"),
            PersonelID = r.GetNullableInt32("PersonelID"),
            KullaniciAdi = r.GetString("KullaniciAdi"),
            SifreHash = r.GetString("SifreHash"),
            Rol = r.GetString("Rol")
        };
        return (user, r.GetNullableString("AdSoyad"));
    }

    public async Task UpdatePasswordHashAsync(int kullaniciId, string newHash)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand(
            "UPDATE Kullanici SET SifreHash = @Hash WHERE KullaniciID = @Id;", conn);
        cmd.Parameters.AddWithValue("@Hash", newHash);
        cmd.Parameters.AddWithValue("@Id", kullaniciId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<int> UpgradePlaceholderHashesAsync(string demoHash)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand(
            "UPDATE Kullanici SET SifreHash = @Hash WHERE SifreHash = '$2b$12$ORNEK_HASH_DEGISTIRIN';", conn);
        cmd.Parameters.AddWithValue("@Hash", demoHash);
        return await cmd.ExecuteNonQueryAsync();
    }

    public async Task<(int KullaniciID, int MisafirID)> RegisterMisafirAsync(RegisterMisafirRequest req, string sifreHash)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();

        try
        {
            const string sqlMisafir = """
                INSERT INTO Misafir (Ad, Soyad, KimlikNo, Telefon, Eposta, DogumTarihi)
                VALUES (@Ad, @Soyad, @KimlikNo, @Telefon, @Eposta, @DogumTarihi);
                SELECT LAST_INSERT_ID();
                """;
            await using var cmd1 = new MySqlCommand(sqlMisafir, conn, tx);
            cmd1.Parameters.AddWithValue("@Ad", req.Ad.Trim());
            cmd1.Parameters.AddWithValue("@Soyad", req.Soyad.Trim());
            cmd1.Parameters.AddWithValue("@KimlikNo", req.KimlikNo.Trim());
            cmd1.Parameters.AddWithValue("@Telefon", (object?)req.Telefon?.Trim() ?? DBNull.Value);
            cmd1.Parameters.AddWithValue("@Eposta", req.Eposta.Trim());
            cmd1.Parameters.AddWithValue("@DogumTarihi", (object?)req.DogumTarihi?.Date ?? DBNull.Value);
            var misafirId = Convert.ToInt32(await cmd1.ExecuteScalarAsync());

            const string sqlUser = """
                INSERT INTO Kullanici (MisafirID, PersonelID, KullaniciAdi, SifreHash, Rol)
                VALUES (@MisafirID, NULL, @KullaniciAdi, @SifreHash, 'misafir');
                SELECT LAST_INSERT_ID();
                """;
            await using var cmd2 = new MySqlCommand(sqlUser, conn, tx);
            cmd2.Parameters.AddWithValue("@MisafirID", misafirId);
            cmd2.Parameters.AddWithValue("@KullaniciAdi", req.KullaniciAdi.Trim());
            cmd2.Parameters.AddWithValue("@SifreHash", sifreHash);
            var kullaniciId = Convert.ToInt32(await cmd2.ExecuteScalarAsync());

            await tx.CommitAsync();
            return (kullaniciId, misafirId);
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}
