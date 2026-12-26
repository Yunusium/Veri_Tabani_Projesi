using OtelRezervasyon.API.DTOs;
using OtelRezervasyon.API.Entities;
using OtelRezervasyon.API.Repositories;

namespace OtelRezervasyon.API.Services;

public class KonaklamaService
{
    private readonly KonaklamaRepository _repo;

    public KonaklamaService(KonaklamaRepository repo) => _repo = repo;

    public Task<List<BugunGirisCikisView>> GetBugunGirisCikisAsync() => _repo.GetBugunGirisCikisAsync();
    public Task<List<Konaklama>> GetKonaklamalarAsync(int? misafirId = null, bool sadeceAktif = false) =>
        _repo.GetKonaklamalarAsync(misafirId, sadeceAktif);
    public Task<int?> GetMisafirIdByKonaklamaAsync(int konaklamaId) => _repo.GetMisafirIdByKonaklamaAsync(konaklamaId);
    public Task<int> CheckInAsync(int rezervasyonId, int personelId) => _repo.CheckInAsync(rezervasyonId, personelId);
    public Task<List<KonaklamaHizmeti>> GetHizmetlerAsync(int konaklamaId) => _repo.GetHizmetlerAsync(konaklamaId);
    public Task<int> AddHizmetAsync(int konaklamaId, KonaklamaHizmetiRequest req) => _repo.AddHizmetAsync(konaklamaId, req);
    public Task<decimal> GetToplamTutarAsync(int konaklamaId) => _repo.GetToplamTutarAsync(konaklamaId);
    public Task<List<Odeme>> GetOdemelerAsync(int konaklamaId) => _repo.GetOdemelerAsync(konaklamaId);
    public Task<int> AddOdemeAsync(OdemeRequest req) => _repo.AddOdemeAsync(req);
    public Task CheckOutAsync(int rezervasyonId, string odemeTuru) => _repo.CheckOutAsync(rezervasyonId, odemeTuru);
}

public class RaporService
{
    private readonly RaporRepository _repo;
    private readonly BildirimService _bildirim;

    public RaporService(RaporRepository repo, BildirimService bildirim)
    {
        _repo = repo;
        _bildirim = bildirim;
    }

    public Task<AylikRaporResult> GetAylikRaporAsync(int yil, int ay) => _repo.GetAylikRaporAsync(yil, ay);

    public async Task<List<AylikRaporResult>> GetYillikGrafikAsync(int yil)
    {
        var list = new List<AylikRaporResult>();
        for (int ay = 1; ay <= 12; ay++)
            list.Add(await _repo.GetAylikRaporAsync(yil, ay));
        return list;
    }

    public Task<List<IslemLog>> GetIslemLoglariAsync(int limit = 100) => _repo.GetIslemLoglariAsync(limit);
    public List<BildirimLog> GetBildirimler() => _bildirim.GetBildirimler();
}
