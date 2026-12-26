using OtelRezervasyon.API.DTOs;
using OtelRezervasyon.API.Entities;
using OtelRezervasyon.API.Middleware;
using OtelRezervasyon.API.Repositories;

namespace OtelRezervasyon.API.Services;

public class RezervasyonService
{
    private readonly RezervasyonRepository _repo;
    private readonly OtelYonetimRepository _otelRepo;
    private readonly BildirimService _bildirim;

    public RezervasyonService(
        RezervasyonRepository repo,
        OtelYonetimRepository otelRepo,
        BildirimService bildirim)
    {
        _repo = repo;
        _otelRepo = otelRepo;
        _bildirim = bildirim;
    }

    public Task<List<BosOdaResult>> GetBosOdalarAsync(DateTime giris, DateTime cikis, int? odaTipiId) =>
        _repo.GetBosOdalarAsync(giris, cikis, odaTipiId);

    public Task<List<Rezervasyon>> GetRezervasyonlarAsync(int? misafirId = null) =>
        _repo.GetRezervasyonlarAsync(misafirId);

    public Task<Rezervasyon?> GetByIdAsync(int id) => _repo.GetByIdAsync(id);

    /// <summary>
    /// Rezervasyon isteğini veritabanına gitmeden önce doğrular:
    /// tarih sırası, geçmiş tarih, oda varlığı, bakım durumu ve kişi sayısı / kapasite.
    /// (Oda çakışması hâlâ trigger tarafından kontrol edilir.)
    /// </summary>
    private async Task DogrulaAsync(int odaId, DateTime giris, DateTime cikis, int kisiSayisi, bool yeniKayit)
    {
        if (cikis.Date <= giris.Date)
            throw new InvalidOperationException("Çıkış tarihi giriş tarihinden sonra olmalıdır.");

        if (yeniKayit && giris.Date < DateTime.Today)
            throw new InvalidOperationException("Geçmiş bir tarih için rezervasyon oluşturulamaz.");

        var oda = await _repo.GetOdaKapasiteDurumAsync(odaId)
            ?? throw new KeyNotFoundException("Oda bulunamadı.");

        if (yeniKayit && oda.Durum == "bakimda")
            throw new InvalidOperationException("Bu oda bakımda olduğu için rezerve edilemez.");

        if (kisiSayisi > oda.Kapasite)
            throw new InvalidOperationException(
                $"Kişi sayısı ({kisiSayisi}) oda kapasitesini ({oda.Kapasite}) aşıyor.");
    }

    public async Task<int> CreateAsync(int misafirId, RezervasyonCreateRequest req, string role)
    {
        await DogrulaAsync(req.OdaID, req.GirisTarihi, req.CikisTarihi, req.KisiSayisi, yeniKayit: true);

        var durum = role is "resepsiyon" or "yonetici"
            ? (string.IsNullOrWhiteSpace(req.Durum) ? "onayli" : req.Durum!)
            : "beklemede";

       
        var rezId = await _repo.CreateAsync(misafirId, req, durum);

        var misafir = await _otelRepo.GetMisafirByIdAsync(misafirId);
        if (misafir is not null)
        {
            await _bildirim.GonderAsync(
                misafir.Eposta,
                $"Rezervasyon Oluşturuldu (#{rezId})",
                $"Sayın {misafir.Ad} {misafir.Soyad}, {req.GirisTarihi:dd.MM.yyyy} - {req.CikisTarihi:dd.MM.yyyy} tarihli rezervasyonunuz ({durum}) oluşturulmuştur.");
        }

        return rezId;
    }

    public async Task<bool> UpdateAsync(int id, RezervasyonUpdateRequest req)
    {
        var mevcut = await _repo.GetByIdAsync(id)
            ?? throw new KeyNotFoundException("Rezervasyon bulunamadı.");

        if (mevcut.Durum == "tamamlandi")
            throw new InvalidOperationException("Tamamlanmış rezervasyon güncellenemez.");
        if (req.Durum == "tamamlandi")
            throw new InvalidOperationException("Durum 'tamamlandi' elle atanamaz; check-out kullanın.");
        if (mevcut.KonaklamaID.HasValue && req.Durum != mevcut.Durum)
            throw new InvalidOperationException("Check-in yapılmış rezervasyonun durumu değiştirilemez.");

        await DogrulaAsync(req.OdaID, req.GirisTarihi, req.CikisTarihi, req.KisiSayisi, yeniKayit: false);
        return await _repo.UpdateAsync(id, req);
    }

    public async Task<bool> CancelAsync(int id, int? talepEdenMisafirId, string role)
    {
        var rez = await _repo.GetByIdAsync(id)
            ?? throw new KeyNotFoundException("Rezervasyon bulunamadı.");

        if (role == "misafir" && rez.MisafirID != talepEdenMisafirId)
            throw new ForbiddenException("Sadece kendi rezervasyonunuzu iptal edebilirsiniz.");

        var ok = await _repo.CancelAsync(id);
        if (ok)
        {
            var misafir = await _otelRepo.GetMisafirByIdAsync(rez.MisafirID);
            if (misafir is not null)
            {
                await _bildirim.GonderAsync(
                    misafir.Eposta,
                    $"Rezervasyon İptal Edildi (#{id})",
                    $"Sayın {misafir.Ad} {misafir.Soyad}, #{id} numaralı rezervasyonunuz iptal edilmiştir.");
            }
        }
        return ok;
    }

    public Task<bool> DeleteAsync(int id) => _repo.DeleteAsync(id);
}
