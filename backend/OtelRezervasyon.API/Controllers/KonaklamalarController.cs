using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OtelRezervasyon.API.DTOs;
using OtelRezervasyon.API.Services;

namespace OtelRezervasyon.API.Controllers;

[ApiController]
[Route("api/konaklamalar")]
[Authorize]
public class KonaklamalarController : ControllerBase
{
    private readonly KonaklamaService _service;

    public KonaklamalarController(KonaklamaService service) => _service = service;

    /// <summary>VIEW (v_bugun_giris_cikis): Bugün giriş ve çıkış yapacak misafir listesi.</summary>
    [HttpGet("bugun")]
    [Authorize(Roles = "resepsiyon,yonetici")]
    public async Task<IActionResult> GetBugunGirisCikis() => Ok(await _service.GetBugunGirisCikisAsync());

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool sadeceAktif = false)
    {
        if (User.GetRol() == "misafir")
        {
            var misafirId = User.GetMisafirId();
            if (!misafirId.HasValue) return Forbid();
            return Ok(await _service.GetKonaklamalarAsync(misafirId.Value, sadeceAktif));
        }
        return Ok(await _service.GetKonaklamalarAsync(null, sadeceAktif));
    }

    /// <summary>Check-in işlemi (trg_konaklama_checkin trigger'ı odayı otomatik 'dolu' yapar).</summary>
    [HttpPost("checkin")]
    [Authorize(Roles = "resepsiyon,yonetici")]
    public async Task<IActionResult> CheckIn([FromBody] CheckInRequest req)
    {
        var personelId = req.PersonelID ?? User.GetPersonelId()
            ?? throw new InvalidOperationException("PersonelID bulunamadı.");
        var id = await _service.CheckInAsync(req.RezervasyonID, personelId);
        return Created(string.Empty, new { konaklamaId = id, mesaj = "Check-in tamamlandı, oda durumu 'dolu' olarak güncellendi." });
    }

    [HttpGet("{konaklamaId:int}/hizmetler")]
    public async Task<IActionResult> GetHizmetler(int konaklamaId) =>
        Ok(await _service.GetHizmetlerAsync(konaklamaId));

    [HttpPost("{konaklamaId:int}/hizmet")]
    [Authorize(Roles = "resepsiyon,yonetici")]
    public async Task<IActionResult> AddHizmet(int konaklamaId, [FromBody] KonaklamaHizmetiRequest req)
    {
        var id = await _service.AddHizmetAsync(konaklamaId, req);
        return Created(string.Empty, new { konaklamaHizmetiId = id, mesaj = "Ek hizmet eklendi." });
    }

    /// <summary>STORED PROCEDURE (sp_konaklama_tutari): Sezonluk oda geceleri + ek hizmetler toplamını hesaplar.</summary>
    [HttpGet("{konaklamaId:int}/tutar")]
    public async Task<IActionResult> GetToplamTutar(int konaklamaId)
    {
        var toplam = await _service.GetToplamTutarAsync(konaklamaId);
        return Ok(new { konaklamaId, toplamTutar = toplam });
    }

    [HttpGet("{konaklamaId:int}/odemeler")]
    public async Task<IActionResult> GetOdemeler(int konaklamaId) =>
        Ok(await _service.GetOdemelerAsync(konaklamaId));

    [HttpPost("odeme")]
    [Authorize(Roles = "resepsiyon,yonetici")]
    public async Task<IActionResult> AddOdeme([FromBody] OdemeRequest req)
    {
        var id = await _service.AddOdemeAsync(req);
        return Created(string.Empty, new { odemeId = id, mesaj = "Kısmi ödeme kaydedildi." });
    }

    /// <summary>TRANSACTION + SP (sp_checkout): Konaklamayı kapatır, ödemeyi alır, odayı temizliğe alır; hata olursa ROLLBACK.</summary>
    [HttpPost("checkout")]
    [Authorize(Roles = "resepsiyon,yonetici")]
    public async Task<IActionResult> CheckOut([FromBody] CheckOutRequest req)
    {
        await _service.CheckOutAsync(req.RezervasyonID, req.OdemeTuru);
        return Ok(new { mesaj = "Check-out tek transaction içinde tamamlandı. Ödeme kaydedildi ve oda 'temizlikte' durumuna alındı." });
    }
}

[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = "yonetici")]
public class RaporlarController : ControllerBase
{
    private readonly RaporService _service;

    public RaporlarController(RaporService service) => _service = service;

    /// <summary>STORED PROCEDURE (sp_aylik_rapor): Seçilen yıl ve ay için doluluk oranı ve gelir raporu.</summary>
    [HttpGet("aylik")]
    public async Task<IActionResult> GetAylikRapor([FromQuery] int yil, [FromQuery] int ay) =>
        Ok(await _service.GetAylikRaporAsync(yil, ay));

    /// <summary>Ek Puan: Seçilen yılın 12 ayı için grafik verisi.</summary>
    [HttpGet("yillik-grafik")]
    public async Task<IActionResult> GetYillikGrafik([FromQuery] int yil) =>
        Ok(await _service.GetYillikGrafikAsync(yil));

    /// <summary>Trigger'lar tarafından doldurulan IslemLog kayıtlarını döner.</summary>
    [HttpGet("loglar")]
    public async Task<IActionResult> GetLoglar([FromQuery] int limit = 100) =>
        Ok(await _service.GetIslemLoglariAsync(limit));

    /// <summary>Ek Puan: Gönderilen / simüle edilen e-posta bildirim geçmişi.</summary>
    [HttpGet("bildirimler")]
    public IActionResult GetBildirimler() => Ok(_service.GetBildirimler());
}
