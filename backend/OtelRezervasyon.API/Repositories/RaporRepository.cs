using System.Data;
using MySqlConnector;
using OtelRezervasyon.API.Entities;

namespace OtelRezervasyon.API.Repositories;

public class RaporRepository
{
    private readonly IDbConnectionFactory _db;

    public RaporRepository(IDbConnectionFactory db) => _db = db;

    // STORED PROCEDURE: sp_aylik_rapor
    public async Task<AylikRaporResult> GetAylikRaporAsync(int yil, int ay)
    {
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand("sp_aylik_rapor", conn);
        cmd.CommandType = CommandType.StoredProcedure;
        cmd.Parameters.AddWithValue("p_yil", yil);
        cmd.Parameters.AddWithValue("p_ay", ay);

        await using var r = await cmd.ExecuteReaderAsync();
        if (await r.ReadAsync())
        {
            return new AylikRaporResult
            {
                Yil = r.GetInt32("Yil"),
                Ay = r.GetInt32("Ay"),
                DoluGece = r.GetInt32("DoluGece"),
                KapasiteGece = r.GetInt32("KapasiteGece"),
                DolulukOrani = r.GetDecimal("DolulukOrani"),
                Gelir = r.GetDecimal("Gelir")
            };
        }

        return new AylikRaporResult { Yil = yil, Ay = ay };
    }

    public async Task<List<IslemLog>> GetIslemLoglariAsync(int limit = 100)
    {
        var list = new List<IslemLog>();
        await using var conn = await _db.CreateOpenConnectionAsync();
        await using var cmd = new MySqlCommand(
            "SELECT * FROM IslemLog ORDER BY IslemLogID DESC LIMIT @Lim;", conn);
        cmd.Parameters.AddWithValue("@Lim", limit);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new IslemLog
            {
                IslemLogID = r.GetInt32("IslemLogID"),
                TabloAdi = r.GetString("TabloAdi"),
                IslemTuru = r.GetString("IslemTuru"),
                KayitID = r.GetInt32("KayitID"),
                EskiDeger = r.GetNullableString("EskiDeger"),
                YeniDeger = r.GetNullableString("YeniDeger"),
                IslemZamani = r.GetDateTime("IslemZamani")
            });
        }
        return list;
    }
}
