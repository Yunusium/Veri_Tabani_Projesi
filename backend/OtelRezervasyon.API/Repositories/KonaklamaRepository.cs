using System.Data;
using MySqlConnector;
using OtelRezervasyon.API.DTOs;
using OtelRezervasyon.API.Entities;

namespace OtelRezervasyon.API.Repositories;

public class KonaklamaRepository
{
    private readonly IDbConnectionFactory _db;

    public KonaklamaRepository(IDbConnectionFactory db) => _db = db;

    // VIEW: v_bugun_giris_cikis
    public async Task<List<BugunGirisCikisView>> GetBugunGirisCikisAsync()
    {
        var list = new List<BugunGirisCikisView>();
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM v_bugun_giris_cikis ORDER BY Islem, OdaNo;", conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new BugunGirisCikisView
            {
                Islem = r.GetString("Islem"),
                RezervasyonID = r.GetInt32("RezervasyonID"),
                Misafir = r.GetString("Misafir"),
                OdaNo = r.GetString("OdaNo"),
                Tarih = r.GetDateTime("Tarih")
            });
        }
        return list;
    }

    public async Task<List<Konaklama>> GetKonaklamalarAsync(int? misafirId = null, bool sadeceAktif = false)
    {
        var list = new List<Konaklama>();
        await using var conn = await _db.CreateOpenConnectionAsync();

        var sql = """
            SELECT k.*, CONCAT(m.Ad, ' ', m.Soyad) AS MisafirAdSoyad,
                   o.OdaNo, t.TipAdi, CONCAT(p.Ad, ' ', p.Soyad) AS PersonelAdSoyad,
                   r.GirisTarihi AS PlanlananGiris, r.CikisTarihi AS PlanlananCikis,
                   COALESCE((SELECT SUM(od.Tutar) FROM Odeme od WHERE od.KonaklamaID = k.KonaklamaID), 0) AS OdenenTutar
            FROM Konaklama k
            JOIN Rezervasyon r ON r.RezervasyonID = k.RezervasyonID
            JOIN Misafir m ON m.MisafirID = r.MisafirID
            JOIN Oda o ON o.OdaID = r.OdaID
            JOIN OdaTipi t ON t.OdaTipiID = o.OdaTipiID
            JOIN Personel p ON p.PersonelID = k.PersonelID
            WHERE 1=1
            """;

        if (misafirId.HasValue) sql += " AND r.MisafirID = @MisafirID";
        if (sadeceAktif) sql += " AND k.GercekCikis IS NULL";
        sql += " ORDER BY k.KonaklamaID DESC LIMIT 150;";

        await using var cmd = new MySqlCommand(sql, conn);
        if (misafirId.HasValue) cmd.Parameters.AddWithValue("@MisafirID", misafirId.Value);

        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new Konaklama
            {
                KonaklamaID = r.GetInt32("KonaklamaID"),
                RezervasyonID = r.GetInt32("RezervasyonID"),
                PersonelID = r.GetInt32("PersonelID"),
                GercekGiris = r.GetDateTime("GercekGiris"),
                GercekCikis = r.GetNullableDateTime("GercekCikis"),
                MisafirAdSoyad = r.GetString("MisafirAdSoyad"),
                OdaNo = r.GetString("OdaNo"),
                TipAdi = r.GetString("TipAdi"),
                PersonelAdSoyad = r.GetString("PersonelAdSoyad"),
                PlanlananGiris = r.GetDateTime("PlanlananGiris"),
                PlanlananCikis = r.GetDateTime("PlanlananCikis"),
                OdenenTutar = r.GetDecimal("OdenenTutar")
            });
        }
        return list;
    }

    public async Task<int> CheckInAsync(int rezervasyonId, int personelId)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        try
        {
            // İptal veya tamamlanmış rezervasyona check-in engelle
            await using var cmdRez = new MySqlCommand(
                "SELECT Durum FROM Rezervasyon WHERE RezervasyonID = @RezId FOR UPDATE;", conn, tx);
            cmdRez.Parameters.AddWithValue("@RezId", rezervasyonId);
            var durumObj = await cmdRez.ExecuteScalarAsync();
            if (durumObj is null)
                throw new InvalidOperationException("Rezervasyon bulunamadı.");
            var durum = durumObj.ToString();
            if (durum is "iptal" or "tamamlandi")
                throw new InvalidOperationException($"'{durum}' durumundaki rezervasyona check-in yapılamaz.");

            if (durum == "beklemede")
            {
                await using var cmdUpd = new MySqlCommand(
                    "UPDATE Rezervasyon SET Durum = 'onayli' WHERE RezervasyonID = @RezId;", conn, tx);
                cmdUpd.Parameters.AddWithValue("@RezId", rezervasyonId);
                await cmdUpd.ExecuteNonQueryAsync();
            }

            // Konaklama INSERT -> trg_konaklama_checkin trigger'ı odayı otomatik 'dolu' yapar
            await using var cmdIns = new MySqlCommand("""
                INSERT INTO Konaklama (RezervasyonID, PersonelID, GercekGiris)
                VALUES (@RezId, @PerId, NOW());
                SELECT LAST_INSERT_ID();
                """, conn, tx);
            cmdIns.Parameters.AddWithValue("@RezId", rezervasyonId);
            cmdIns.Parameters.AddWithValue("@PerId", personelId);
            var id = Convert.ToInt32(await cmdIns.ExecuteScalarAsync());

            await tx.CommitAsync();
            return id;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<List<KonaklamaHizmeti>> GetHizmetlerAsync(int konaklamaId)
    {
        var list = new List<KonaklamaHizmeti>();
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            SELECT kh.*, e.HizmetAdi, e.BirimFiyat
            FROM KonaklamaHizmeti kh
            JOIN EkHizmet e ON e.EkHizmetID = kh.EkHizmetID
            WHERE kh.KonaklamaID = @Id
            ORDER BY kh.KonaklamaHizmetiID;
            """, conn);
        cmd.Parameters.AddWithValue("@Id", konaklamaId);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new KonaklamaHizmeti
            {
                KonaklamaHizmetiID = r.GetInt32("KonaklamaHizmetiID"),
                KonaklamaID = r.GetInt32("KonaklamaID"),
                EkHizmetID = r.GetInt32("EkHizmetID"),
                Adet = r.GetInt32("Adet"),
                Tarih = r.GetDateTime("Tarih"),
                HizmetAdi = r.GetString("HizmetAdi"),
                BirimFiyat = r.GetDecimal("BirimFiyat")
            });
        }
        return list;
    }

    public async Task<int> AddHizmetAsync(int konaklamaId, KonaklamaHizmetiRequest req)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            INSERT INTO KonaklamaHizmeti (KonaklamaID, EkHizmetID, Adet, Tarih)
            VALUES (@KonId, @HizId, @Adet, @Tarih);
            SELECT LAST_INSERT_ID();
            """, conn);
        cmd.Parameters.AddWithValue("@KonId", konaklamaId);
        cmd.Parameters.AddWithValue("@HizId", req.EkHizmetID);
        cmd.Parameters.AddWithValue("@Adet", req.Adet);
        cmd.Parameters.AddWithValue("@Tarih", (req.Tarih ?? DateTime.Today).Date);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    // STORED PROCEDURE: sp_konaklama_tutari
    public async Task<decimal> GetToplamTutarAsync(int konaklamaId)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("sp_konaklama_tutari", conn);
        cmd.CommandType = CommandType.StoredProcedure;
        cmd.Parameters.AddWithValue("p_konaklama_id", konaklamaId);
        var outParam = new MySqlParameter("p_toplam", MySqlDbType.Decimal)
        {
            Direction = ParameterDirection.Output
        };
        cmd.Parameters.Add(outParam);
        await cmd.ExecuteNonQueryAsync();
        return outParam.Value == DBNull.Value ? 0m : Convert.ToDecimal(outParam.Value);
    }

    public async Task<List<Odeme>> GetOdemelerAsync(int konaklamaId)
    {
        var list = new List<Odeme>();
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand(
            "SELECT * FROM Odeme WHERE KonaklamaID = @Id ORDER BY OdemeTarihi DESC;", conn);
        cmd.Parameters.AddWithValue("@Id", konaklamaId);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new Odeme
            {
                OdemeID = r.GetInt32("OdemeID"),
                KonaklamaID = r.GetInt32("KonaklamaID"),
                Tutar = r.GetDecimal("Tutar"),
                OdemeTuru = r.GetString("OdemeTuru"),
                OdemeTarihi = r.GetDateTime("OdemeTarihi")
            });
        }
        return list;
    }

    public async Task<int> AddOdemeAsync(OdemeRequest req)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            INSERT INTO Odeme (KonaklamaID, Tutar, OdemeTuru, OdemeTarihi)
            VALUES (@KonId, @Tutar, @Tur, NOW());
            SELECT LAST_INSERT_ID();
            """, conn);
        cmd.Parameters.AddWithValue("@KonId", req.KonaklamaID);
        cmd.Parameters.AddWithValue("@Tutar", req.Tutar);
        cmd.Parameters.AddWithValue("@Tur", req.OdemeTuru.Trim());
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    // STORED PROCEDURE + TRANSACTION: sp_checkout
    public async Task CheckOutAsync(int rezervasyonId, string odemeTuru)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("sp_checkout", conn);
        cmd.CommandType = CommandType.StoredProcedure;
        cmd.Parameters.AddWithValue("p_rezervasyon_id", rezervasyonId);
        cmd.Parameters.AddWithValue("p_odeme_turu", odemeTuru.Trim());
        await cmd.ExecuteNonQueryAsync();
    }
}
