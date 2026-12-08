using MySqlConnector;
using OtelRezervasyon.API.DTOs;
using OtelRezervasyon.API.Entities;

namespace OtelRezervasyon.API.Repositories;

public class OtelYonetimRepository
{
    private readonly IDbConnectionFactory _db;

    public OtelYonetimRepository(IDbConnectionFactory db) => _db = db;

    // --- ODA TİPLERİ ---
    public async Task<List<OdaTipi>> GetOdaTipleriAsync()
    {
        var list = new List<OdaTipi>();
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM OdaTipi ORDER BY OdaTipiID;", conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new OdaTipi
            {
                OdaTipiID = r.GetInt32("OdaTipiID"),
                TipAdi = r.GetString("TipAdi"),
                Kapasite = r.GetInt32("Kapasite"),
                Aciklama = r.GetNullableString("Aciklama"),
                TemelFiyat = r.GetDecimal("TemelFiyat")
            });
        }
        return list;
    }

    public async Task<int> CreateOdaTipiAsync(OdaTipiRequest req)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            INSERT INTO OdaTipi (TipAdi, Kapasite, Aciklama, TemelFiyat)
            VALUES (@TipAdi, @Kapasite, @Aciklama, @TemelFiyat);
            SELECT LAST_INSERT_ID();
            """, conn);
        cmd.Parameters.AddWithValue("@TipAdi", req.TipAdi.Trim());
        cmd.Parameters.AddWithValue("@Kapasite", req.Kapasite);
        cmd.Parameters.AddWithValue("@Aciklama", (object?)req.Aciklama?.Trim() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@TemelFiyat", req.TemelFiyat);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public async Task<bool> UpdateOdaTipiAsync(int id, OdaTipiRequest req)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            UPDATE OdaTipi
            SET TipAdi = @TipAdi, Kapasite = @Kapasite, Aciklama = @Aciklama, TemelFiyat = @TemelFiyat
            WHERE OdaTipiID = @Id;
            """, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@TipAdi", req.TipAdi.Trim());
        cmd.Parameters.AddWithValue("@Kapasite", req.Kapasite);
        cmd.Parameters.AddWithValue("@Aciklama", (object?)req.Aciklama?.Trim() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@TemelFiyat", req.TemelFiyat);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteOdaTipiAsync(int id)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("DELETE FROM OdaTipi WHERE OdaTipiID = @Id;", conn);
        cmd.Parameters.AddWithValue("@Id", id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    // --- ODALAR ---
    public async Task<List<Oda>> GetOdalarAsync()
    {
        var list = new List<Oda>();
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            SELECT o.OdaID, o.OdaTipiID, o.OdaNo, o.Kat, o.Durum, t.TipAdi, t.Kapasite, t.TemelFiyat
            FROM Oda o
            JOIN OdaTipi t ON t.OdaTipiID = o.OdaTipiID
            ORDER BY o.OdaNo;
            """, conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new Oda
            {
                OdaID = r.GetInt32("OdaID"),
                OdaTipiID = r.GetInt32("OdaTipiID"),
                OdaNo = r.GetString("OdaNo"),
                Kat = r.GetInt32("Kat"),
                Durum = r.GetString("Durum"),
                TipAdi = r.GetString("TipAdi"),
                Kapasite = r.GetInt32("Kapasite"),
                TemelFiyat = r.GetDecimal("TemelFiyat")
            });
        }
        return list;
    }

    // VIEW: v_oda_durumu
    public async Task<List<OdaDurumuView>> GetOdaDurumuViewAsync()
    {
        var list = new List<OdaDurumuView>();
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM v_oda_durumu ORDER BY OdaNo;", conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new OdaDurumuView
            {
                OdaID = r.GetInt32("OdaID"),
                OdaNo = r.GetString("OdaNo"),
                Kat = r.GetInt32("Kat"),
                TipAdi = r.GetString("TipAdi"),
                Durum = r.GetString("Durum"),
                SonTemizlik = r.GetNullableDateTime("SonTemizlik")
            });
        }
        return list;
    }

    public async Task<int> CreateOdaAsync(OdaRequest req)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            INSERT INTO Oda (OdaTipiID, OdaNo, Kat, Durum)
            VALUES (@OdaTipiID, @OdaNo, @Kat, @Durum);
            SELECT LAST_INSERT_ID();
            """, conn);
        cmd.Parameters.AddWithValue("@OdaTipiID", req.OdaTipiID);
        cmd.Parameters.AddWithValue("@OdaNo", req.OdaNo.Trim());
        cmd.Parameters.AddWithValue("@Kat", req.Kat);
        cmd.Parameters.AddWithValue("@Durum", req.Durum.Trim());
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public async Task<bool> UpdateOdaAsync(int id, OdaRequest req)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            UPDATE Oda SET OdaTipiID = @OdaTipiID, OdaNo = @OdaNo, Kat = @Kat, Durum = @Durum
            WHERE OdaID = @Id;
            """, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@OdaTipiID", req.OdaTipiID);
        cmd.Parameters.AddWithValue("@OdaNo", req.OdaNo.Trim());
        cmd.Parameters.AddWithValue("@Kat", req.Kat);
        cmd.Parameters.AddWithValue("@Durum", req.Durum.Trim());
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> UpdateOdaDurumAsync(int id, string durum)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("UPDATE Oda SET Durum = @Durum WHERE OdaID = @Id;", conn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@Durum", durum.Trim());
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteOdaAsync(int id)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("DELETE FROM Oda WHERE OdaID = @Id;", conn);
        cmd.Parameters.AddWithValue("@Id", id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    // --- SEZON FİYATLARI ---
    public async Task<List<SezonFiyati>> GetSezonFiyatlariAsync()
    {
        var list = new List<SezonFiyati>();
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            SELECT s.*, t.TipAdi
            FROM SezonFiyati s
            JOIN OdaTipi t ON t.OdaTipiID = s.OdaTipiID
            ORDER BY s.OdaTipiID, s.BaslangicTarihi;
            """, conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new SezonFiyati
            {
                SezonFiyatiID = r.GetInt32("SezonFiyatiID"),
                OdaTipiID = r.GetInt32("OdaTipiID"),
                BaslangicTarihi = r.GetDateTime("BaslangicTarihi"),
                BitisTarihi = r.GetDateTime("BitisTarihi"),
                GecelikFiyat = r.GetDecimal("GecelikFiyat"),
                TipAdi = r.GetString("TipAdi")
            });
        }
        return list;
    }

    public async Task<int> CreateSezonFiyatiAsync(SezonFiyatiRequest req)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            INSERT INTO SezonFiyati (OdaTipiID, BaslangicTarihi, BitisTarihi, GecelikFiyat)
            VALUES (@OdaTipiID, @Baslangic, @Bitis, @Fiyat);
            SELECT LAST_INSERT_ID();
            """, conn);
        cmd.Parameters.AddWithValue("@OdaTipiID", req.OdaTipiID);
        cmd.Parameters.AddWithValue("@Baslangic", req.BaslangicTarihi.Date);
        cmd.Parameters.AddWithValue("@Bitis", req.BitisTarihi.Date);
        cmd.Parameters.AddWithValue("@Fiyat", req.GecelikFiyat);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public async Task<bool> UpdateSezonFiyatiAsync(int id, SezonFiyatiRequest req)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            UPDATE SezonFiyati
            SET OdaTipiID = @OdaTipiID, BaslangicTarihi = @Baslangic, BitisTarihi = @Bitis, GecelikFiyat = @Fiyat
            WHERE SezonFiyatiID = @Id;
            """, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@OdaTipiID", req.OdaTipiID);
        cmd.Parameters.AddWithValue("@Baslangic", req.BaslangicTarihi.Date);
        cmd.Parameters.AddWithValue("@Bitis", req.BitisTarihi.Date);
        cmd.Parameters.AddWithValue("@Fiyat", req.GecelikFiyat);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteSezonFiyatiAsync(int id)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("DELETE FROM SezonFiyati WHERE SezonFiyatiID = @Id;", conn);
        cmd.Parameters.AddWithValue("@Id", id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    // --- EK HİZMETLER ---
    public async Task<List<EkHizmet>> GetEkHizmetlerAsync()
    {
        var list = new List<EkHizmet>();
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM EkHizmet ORDER BY EkHizmetID;", conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new EkHizmet
            {
                EkHizmetID = r.GetInt32("EkHizmetID"),
                HizmetAdi = r.GetString("HizmetAdi"),
                BirimFiyat = r.GetDecimal("BirimFiyat")
            });
        }
        return list;
    }

    public async Task<int> CreateEkHizmetAsync(EkHizmetRequest req)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            INSERT INTO EkHizmet (HizmetAdi, BirimFiyat) VALUES (@Adi, @Fiyat);
            SELECT LAST_INSERT_ID();
            """, conn);
        cmd.Parameters.AddWithValue("@Adi", req.HizmetAdi.Trim());
        cmd.Parameters.AddWithValue("@Fiyat", req.BirimFiyat);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public async Task<bool> UpdateEkHizmetAsync(int id, EkHizmetRequest req)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand(
            "UPDATE EkHizmet SET HizmetAdi = @Adi, BirimFiyat = @Fiyat WHERE EkHizmetID = @Id;", conn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@Adi", req.HizmetAdi.Trim());
        cmd.Parameters.AddWithValue("@Fiyat", req.BirimFiyat);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteEkHizmetAsync(int id)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("DELETE FROM EkHizmet WHERE EkHizmetID = @Id;", conn);
        cmd.Parameters.AddWithValue("@Id", id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    // --- PERSONEL ---
    public async Task<List<Personel>> GetPersonellerAsync()
    {
        var list = new List<Personel>();
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM Personel ORDER BY PersonelID;", conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new Personel
            {
                PersonelID = r.GetInt32("PersonelID"),
                Ad = r.GetString("Ad"),
                Soyad = r.GetString("Soyad"),
                Gorev = r.GetString("Gorev"),
                IseGirisTarihi = r.GetDateTime("IseGirisTarihi")
            });
        }
        return list;
    }

    public async Task<int> CreatePersonelAsync(PersonelRequest req, string? sifreHash)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        try
        {
            await using var cmd = new MySqlCommand("""
                INSERT INTO Personel (Ad, Soyad, Gorev, IseGirisTarihi)
                VALUES (@Ad, @Soyad, @Gorev, @Tarih);
                SELECT LAST_INSERT_ID();
                """, conn, tx);
            cmd.Parameters.AddWithValue("@Ad", req.Ad.Trim());
            cmd.Parameters.AddWithValue("@Soyad", req.Soyad.Trim());
            cmd.Parameters.AddWithValue("@Gorev", req.Gorev.Trim());
            cmd.Parameters.AddWithValue("@Tarih", req.IseGirisTarihi.Date);
            var personelId = Convert.ToInt32(await cmd.ExecuteScalarAsync());

            if (!string.IsNullOrWhiteSpace(req.KullaniciAdi) && !string.IsNullOrWhiteSpace(sifreHash)
                && (req.Gorev == "resepsiyon" || req.Gorev == "yonetici"))
            {
                await using var cmdUser = new MySqlCommand("""
                    INSERT INTO Kullanici (MisafirID, PersonelID, KullaniciAdi, SifreHash, Rol)
                    VALUES (NULL, @PersonelID, @KullaniciAdi, @SifreHash, @Rol);
                    """, conn, tx);
                cmdUser.Parameters.AddWithValue("@PersonelID", personelId);
                cmdUser.Parameters.AddWithValue("@KullaniciAdi", req.KullaniciAdi.Trim());
                cmdUser.Parameters.AddWithValue("@SifreHash", sifreHash);
                cmdUser.Parameters.AddWithValue("@Rol", req.Gorev);
                await cmdUser.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
            return personelId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<bool> UpdatePersonelAsync(int id, PersonelRequest req)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            UPDATE Personel SET Ad = @Ad, Soyad = @Soyad, Gorev = @Gorev, IseGirisTarihi = @Tarih
            WHERE PersonelID = @Id;
            """, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@Ad", req.Ad.Trim());
        cmd.Parameters.AddWithValue("@Soyad", req.Soyad.Trim());
        cmd.Parameters.AddWithValue("@Gorev", req.Gorev.Trim());
        cmd.Parameters.AddWithValue("@Tarih", req.IseGirisTarihi.Date);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeletePersonelAsync(int id)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("DELETE FROM Personel WHERE PersonelID = @Id;", conn);
        cmd.Parameters.AddWithValue("@Id", id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    // --- MİSAFİRLER ---
    public async Task<List<Misafir>> GetMisafirlerAsync()
    {
        var list = new List<Misafir>();
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM Misafir ORDER BY MisafirID DESC;", conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(MapMisafir(r));
        }
        return list;
    }

    public async Task<Misafir?> GetMisafirByIdAsync(int id)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM Misafir WHERE MisafirID = @Id;", conn);
        cmd.Parameters.AddWithValue("@Id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? MapMisafir(r) : null;
    }

    public async Task<bool> UpdateMisafirAsync(int id, MisafirUpdateRequest req)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            UPDATE Misafir
            SET Ad = @Ad, Soyad = @Soyad, Telefon = @Telefon, Eposta = @Eposta, DogumTarihi = @Dogum
            WHERE MisafirID = @Id;
            """, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@Ad", req.Ad.Trim());
        cmd.Parameters.AddWithValue("@Soyad", req.Soyad.Trim());
        cmd.Parameters.AddWithValue("@Telefon", (object?)req.Telefon?.Trim() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Eposta", req.Eposta.Trim());
        cmd.Parameters.AddWithValue("@Dogum", (object?)req.DogumTarihi?.Date ?? DBNull.Value);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    private static Misafir MapMisafir(MySqlDataReader r) => new()
    {
        MisafirID = r.GetInt32("MisafirID"),
        Ad = r.GetString("Ad"),
        Soyad = r.GetString("Soyad"),
        KimlikNo = r.GetString("KimlikNo"),
        Telefon = r.GetNullableString("Telefon"),
        Eposta = r.GetString("Eposta"),
        DogumTarihi = r.GetNullableDateTime("DogumTarihi")
    };

    // --- TEMİZLİK KAYITLARI ---
    public async Task<List<TemizlikKaydi>> GetTemizlikKayitlariAsync()
    {
        var list = new List<TemizlikKaydi>();
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("""
            SELECT tk.*, o.OdaNo, CONCAT(p.Ad, ' ', p.Soyad) AS PersonelAdSoyad
            FROM TemizlikKaydi tk
            JOIN Oda o ON o.OdaID = tk.OdaID
            JOIN Personel p ON p.PersonelID = tk.PersonelID
            ORDER BY tk.Tarih DESC
            LIMIT 100;
            """, conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new TemizlikKaydi
            {
                TemizlikKaydiID = r.GetInt32("TemizlikKaydiID"),
                OdaID = r.GetInt32("OdaID"),
                PersonelID = r.GetInt32("PersonelID"),
                Tarih = r.GetDateTime("Tarih"),
                Durum = r.GetString("Durum"),
                OdaNo = r.GetString("OdaNo"),
                PersonelAdSoyad = r.GetString("PersonelAdSoyad")
            });
        }
        return list;
    }

    public async Task<int> CreateTemizlikKaydiAsync(TemizlikCreateRequest req)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        try
        {
            await using var cmd = new MySqlCommand("""
                INSERT INTO TemizlikKaydi (OdaID, PersonelID, Tarih, Durum)
                VALUES (@OdaID, @PersonelID, NOW(), @Durum);
                SELECT LAST_INSERT_ID();
                """, conn, tx);
            cmd.Parameters.AddWithValue("@OdaID", req.OdaID);
            cmd.Parameters.AddWithValue("@PersonelID", req.PersonelID);
            cmd.Parameters.AddWithValue("@Durum", req.Durum);
            var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());

            if (req.Durum == "tamamlandi")
            {
                await using var cmdOda = new MySqlCommand(
                    "UPDATE Oda SET Durum = 'bos' WHERE OdaID = @OdaID AND Durum = 'temizlikte';", conn, tx);
                cmdOda.Parameters.AddWithValue("@OdaID", req.OdaID);
                await cmdOda.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
            return id;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<bool> CompleteTemizlikAsync(int id)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        try
        {
            await using var cmdGet = new MySqlCommand(
                "SELECT OdaID FROM TemizlikKaydi WHERE TemizlikKaydiID = @Id;", conn, tx);
            cmdGet.Parameters.AddWithValue("@Id", id);
            var odaObj = await cmdGet.ExecuteScalarAsync();
            if (odaObj is null) return false;

            await using var cmdUpd = new MySqlCommand(
                "UPDATE TemizlikKaydi SET Durum = 'tamamlandi', Tarih = NOW() WHERE TemizlikKaydiID = @Id;", conn, tx);
            cmdUpd.Parameters.AddWithValue("@Id", id);
            await cmdUpd.ExecuteNonQueryAsync();

            await using var cmdOda = new MySqlCommand(
                "UPDATE Oda SET Durum = 'bos' WHERE OdaID = @OdaID AND Durum = 'temizlikte';", conn, tx);
            cmdOda.Parameters.AddWithValue("@OdaID", Convert.ToInt32(odaObj));
            await cmdOda.ExecuteNonQueryAsync();

            await tx.CommitAsync();
            return true;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}
