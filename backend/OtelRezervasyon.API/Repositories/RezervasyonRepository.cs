using System.Data;
using MySqlConnector;
using OtelRezervasyon.API.DTOs;
using OtelRezervasyon.API.Entities;

namespace OtelRezervasyon.API.Repositories;

public class RezervasyonRepository
{
    private readonly IDbConnectionFactory _db;

    public RezervasyonRepository(IDbConnectionFactory db) => _db = db;

   
    public async Task<List<BosOdaResult>> GetBosOdalarAsync(DateTime giris, DateTime cikis, int? odaTipiId)
    {
        var list = new List<BosOdaResult>();
        await using var conn = await _db.CreateOpenConnectionAsync();

        await using (var cmd = new MySqlCommand("sp_bos_odalar", conn))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("p_giris", giris.Date);
            cmd.Parameters.AddWithValue("p_cikis", cikis.Date);
            cmd.Parameters.AddWithValue("p_oda_tipi_id", odaTipiId ?? 0);

            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                list.Add(new BosOdaResult
                {
                    OdaID = r.GetInt32("OdaID"),
                    OdaNo = r.GetString("OdaNo"),
                    Kat = r.GetInt32("Kat"),
                    OdaTipiID = r.GetInt32("OdaTipiID"),
                    TipAdi = r.GetString("TipAdi"),
                    Kapasite = r.GetInt32("Kapasite"),
                    TemelFiyat = r.GetDecimal("TemelFiyat")
                });
            }
        }

        
        var tipFiyatlari = new Dictionary<int, decimal>();
        foreach (var tipId in list.Select(x => x.OdaTipiID).Distinct())
        {
            const string sqlFiyat = """
                WITH RECURSIVE geceler (tarih, cikis) AS (
                    SELECT @Giris, @Cikis
                    UNION ALL
                    SELECT tarih + INTERVAL 1 DAY, cikis
                    FROM geceler
                    WHERE tarih + INTERVAL 1 DAY < cikis
                )
                SELECT COALESCE(SUM(COALESCE(s.GecelikFiyat, t.TemelFiyat)), 0)
                FROM geceler g
                JOIN OdaTipi t ON t.OdaTipiID = @TipId
                LEFT JOIN SezonFiyati s
                       ON s.OdaTipiID = t.OdaTipiID
                      AND g.tarih BETWEEN s.BaslangicTarihi AND s.BitisTarihi;
                """;
            await using var cmdF = new MySqlCommand(sqlFiyat, conn);
            cmdF.Parameters.AddWithValue("@Giris", giris.Date);
            cmdF.Parameters.AddWithValue("@Cikis", cikis.Date);
            cmdF.Parameters.AddWithValue("@TipId", tipId);
            tipFiyatlari[tipId] = Convert.ToDecimal(await cmdF.ExecuteScalarAsync());
        }

        foreach (var item in list)
        {
            item.TahminiToplamFiyat = tipFiyatlari.TryGetValue(item.OdaTipiID, out var toplam)
                ? toplam
                : item.TemelFiyat;
        }

        return list;
    }

    /// <summary>
    /// Odanın tip kapasitesini ve güncel durumunu döndürür (rezervasyon doğrulaması için).
    /// Oda yoksa null döner.
    /// </summary>
    public async Task<(int Kapasite, string Durum)?> GetOdaKapasiteDurumAsync(int odaId)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            SELECT t.Kapasite, o.Durum
            FROM Oda o
            JOIN OdaTipi t ON t.OdaTipiID = o.OdaTipiID
            WHERE o.OdaID = @OdaID;
            """, conn);
        cmd.Parameters.AddWithValue("@OdaID", odaId);
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return null;
        return (r.GetInt32("Kapasite"), r.GetString("Durum"));
    }

    public async Task<List<Rezervasyon>> GetRezervasyonlarAsync(int? misafirId = null)
    {
        var list = new List<Rezervasyon>();
        await using var conn = await _db.CreateOpenConnectionAsync();
        var sql = """
            SELECT r.*, CONCAT(m.Ad, ' ', m.Soyad) AS MisafirAdSoyad,
                   o.OdaNo, t.TipAdi, k.KonaklamaID
            FROM Rezervasyon r
            JOIN Misafir m ON m.MisafirID = r.MisafirID
            JOIN Oda o ON o.OdaID = r.OdaID
            JOIN OdaTipi t ON t.OdaTipiID = o.OdaTipiID
            LEFT JOIN Konaklama k ON k.RezervasyonID = r.RezervasyonID
            """;
        if (misafirId.HasValue)
            sql += " WHERE r.MisafirID = @MisafirID";
        sql += " ORDER BY r.RezervasyonID DESC LIMIT 250;";

        await using var cmd = new MySqlCommand(sql, conn);
        if (misafirId.HasValue)
            cmd.Parameters.AddWithValue("@MisafirID", misafirId.Value);

        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(MapRezervasyon(r));
        }
        return list;
    }

    public async Task<Rezervasyon?> GetByIdAsync(int id)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        const string sql = """
            SELECT r.*, CONCAT(m.Ad, ' ', m.Soyad) AS MisafirAdSoyad,
                   o.OdaNo, t.TipAdi, k.KonaklamaID
            FROM Rezervasyon r
            JOIN Misafir m ON m.MisafirID = r.MisafirID
            JOIN Oda o ON o.OdaID = r.OdaID
            JOIN OdaTipi t ON t.OdaTipiID = o.OdaTipiID
            LEFT JOIN Konaklama k ON k.RezervasyonID = r.RezervasyonID
            WHERE r.RezervasyonID = @Id;
            """;
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? MapRezervasyon(r) : null;
    }

    public async Task<int> CreateAsync(int misafirId, RezervasyonCreateRequest req, string durum)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        const string sql = """
            INSERT INTO Rezervasyon (MisafirID, OdaID, GirisTarihi, CikisTarihi, KisiSayisi, Durum)
            VALUES (@MisafirID, @OdaID, @Giris, @Cikis, @Kisi, @Durum);
            SELECT LAST_INSERT_ID();
            """;
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@MisafirID", misafirId);
        cmd.Parameters.AddWithValue("@OdaID", req.OdaID);
        cmd.Parameters.AddWithValue("@Giris", req.GirisTarihi.Date);
        cmd.Parameters.AddWithValue("@Cikis", req.CikisTarihi.Date);
        cmd.Parameters.AddWithValue("@Kisi", req.KisiSayisi);
        cmd.Parameters.AddWithValue("@Durum", durum);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public async Task<bool> UpdateAsync(int id, RezervasyonUpdateRequest req)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        const string sql = """
            UPDATE Rezervasyon
            SET OdaID = @OdaID, GirisTarihi = @Giris, CikisTarihi = @Cikis,
                KisiSayisi = @Kisi, Durum = @Durum
            WHERE RezervasyonID = @Id;
            """;
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@OdaID", req.OdaID);
        cmd.Parameters.AddWithValue("@Giris", req.GirisTarihi.Date);
        cmd.Parameters.AddWithValue("@Cikis", req.CikisTarihi.Date);
        cmd.Parameters.AddWithValue("@Kisi", req.KisiSayisi);
        cmd.Parameters.AddWithValue("@Durum", req.Durum);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> CancelAsync(int id)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand(
            """
            UPDATE Rezervasyon r
            SET r.Durum = 'iptal'
            WHERE r.RezervasyonID = @Id
              AND r.Durum IN ('beklemede', 'onayli')
              AND NOT EXISTS (SELECT 1 FROM Konaklama k WHERE k.RezervasyonID = r.RezervasyonID);
            """, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("DELETE FROM Rezervasyon WHERE RezervasyonID = @Id;", conn);
        cmd.Parameters.AddWithValue("@Id", id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    private static Rezervasyon MapRezervasyon(MySqlDataReader r) => new()
    {
        RezervasyonID = r.GetInt32("RezervasyonID"),
        MisafirID = r.GetInt32("MisafirID"),
        OdaID = r.GetInt32("OdaID"),
        GirisTarihi = r.GetDateTime("GirisTarihi"),
        CikisTarihi = r.GetDateTime("CikisTarihi"),
        KisiSayisi = r.GetInt32("KisiSayisi"),
        Durum = r.GetString("Durum"),
        OlusturmaTarihi = r.GetDateTime("OlusturmaTarihi"),
        MisafirAdSoyad = r.GetString("MisafirAdSoyad"),
        OdaNo = r.GetString("OdaNo"),
        TipAdi = r.GetString("TipAdi"),
        KonaklamaID = r.GetNullableInt32("KonaklamaID")
    };
}
