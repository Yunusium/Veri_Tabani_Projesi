using System.Data;
using MySqlConnector;
using OtelRezervasyon.API.DTOs;
using OtelRezervasyon.API.Entities;

namespace OtelRezervasyon.API.Repositories;

public class KonaklamaRepository
{
    private readonly IDbConnectionFactory _db;

    public KonaklamaRepository(IDbConnectionFactory db) => _db = db;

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

    /// <summary>
    /// Bir konaklamanın hangi misafire ait olduğunu döndürür (yetki kontrolü için).
    /// Konaklama yoksa null döner.
    /// </summary>
    public async Task<int?> GetMisafirIdByKonaklamaAsync(int konaklamaId)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            SELECT r.MisafirID
            FROM Konaklama k
            JOIN Rezervasyon r ON r.RezervasyonID = k.RezervasyonID
            WHERE k.KonaklamaID = @Id;
            """, conn);
        cmd.Parameters.AddWithValue("@Id", konaklamaId);
        var obj = await cmd.ExecuteScalarAsync();
        if (obj is null || obj is DBNull) return null;
        return Convert.ToInt32(obj);
    }

    public async Task<int> CheckInAsync(int rezervasyonId, int personelId)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        try
        {
            string durum;
            int odaId;
            DateTime giris, cikis;

            // 1) Rezervasyonu kilitleyerek oku
            await using (var cmdRez = new MySqlCommand("""
                SELECT Durum, OdaID, GirisTarihi, CikisTarihi
                FROM Rezervasyon
                WHERE RezervasyonID = @RezId
                FOR UPDATE;
                """, conn, tx))
            {
                cmdRez.Parameters.AddWithValue("@RezId", rezervasyonId);
                await using var r = await cmdRez.ExecuteReaderAsync();
                if (!await r.ReadAsync())
                    throw new KeyNotFoundException("Rezervasyon bulunamadı.");
                durum = r.GetString("Durum");
                odaId = r.GetInt32("OdaID");
                giris = r.GetDateTime("GirisTarihi");
                cikis = r.GetDateTime("CikisTarihi");
            }

            if (durum is "iptal" or "tamamlandi")
                throw new InvalidOperationException($"'{durum}' durumundaki rezervasyona check-in yapılamaz.");

            // 2) Aynı rezervasyon için ikinci kez check-in yapılmasın
            await using (var cmdVar = new MySqlCommand(
                "SELECT COUNT(*) FROM Konaklama WHERE RezervasyonID = @RezId;", conn, tx))
            {
                cmdVar.Parameters.AddWithValue("@RezId", rezervasyonId);
                if (Convert.ToInt32(await cmdVar.ExecuteScalarAsync()) > 0)
                    throw new InvalidOperationException("Bu rezervasyon için check-in zaten yapılmış.");
            }

            // 3) Tarih penceresi: giriş gününden önce olmaz, çıkış günü ve sonrası olmaz
            var bugun = DateTime.Today;
            if (bugun < giris.Date)
                throw new InvalidOperationException(
                    $"Check-in en erken giriş tarihinde ({giris:dd.MM.yyyy}) yapılabilir.");
            if (bugun >= cikis.Date)
                throw new InvalidOperationException(
                    $"Rezervasyonun çıkış tarihi ({cikis:dd.MM.yyyy}) geçmiş; check-in yapılamaz.");

            // 4) Oda gerçekten boş olmalı (dolu / temizlikte / bakimda ise reddedilir)
            await using (var cmdOda = new MySqlCommand(
                "SELECT Durum FROM Oda WHERE OdaID = @OdaId FOR UPDATE;", conn, tx))
            {
                cmdOda.Parameters.AddWithValue("@OdaId", odaId);
                var odaDurum = (await cmdOda.ExecuteScalarAsync())?.ToString();
                if (odaDurum != "bos")
                    throw new InvalidOperationException(
                        $"Oda şu anda '{odaDurum}' durumunda. Check-in için oda 'bos' olmalıdır.");
            }

            if (durum == "beklemede")
            {
                await using var cmdUpd = new MySqlCommand(
                    "UPDATE Rezervasyon SET Durum = 'onayli' WHERE RezervasyonID = @RezId;", conn, tx);
                cmdUpd.Parameters.AddWithValue("@RezId", rezervasyonId);
                await cmdUpd.ExecuteNonQueryAsync();
            }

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
        await AcikKonaklamaKontrolAsync(conn, konaklamaId);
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

    /// <summary>Konaklama yoksa KeyNotFound, kapatılmışsa InvalidOperation fırlatır.</summary>
    private static async Task AcikKonaklamaKontrolAsync(MySqlConnection conn, int konaklamaId)
    {
        await using var cmd = new MySqlCommand(
            "SELECT GercekCikis FROM Konaklama WHERE KonaklamaID = @Id;", conn);
        cmd.Parameters.AddWithValue("@Id", konaklamaId);
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync())
            throw new KeyNotFoundException("Konaklama bulunamadı.");
        if (!await r.IsDBNullAsync(0))
            throw new InvalidOperationException("Konaklama kapatılmış; işlem yapılamaz.");
    }

    public async Task<int> AddOdemeAsync(OdemeRequest req)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await AcikKonaklamaKontrolAsync(conn, req.KonaklamaID);

        // Toplam borç sp_konaklama_tutari ile hesaplanır; yeni ödeme kalan borcu aşamaz.
        var toplam = await GetToplamTutarAsync(req.KonaklamaID);
        decimal odenen;
        await using (var cmdOdenen = new MySqlCommand(
            "SELECT COALESCE(SUM(Tutar), 0) FROM Odeme WHERE KonaklamaID = @Id;", conn))
        {
            cmdOdenen.Parameters.AddWithValue("@Id", req.KonaklamaID);
            odenen = Convert.ToDecimal(await cmdOdenen.ExecuteScalarAsync());
        }
        var kalan = toplam - odenen;
        if (req.Tutar > kalan)
            throw new InvalidOperationException(
                $"Ödeme tutarı ({req.Tutar:N2}) kalan borcu ({Math.Max(kalan, 0):N2}) aşıyor.");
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
