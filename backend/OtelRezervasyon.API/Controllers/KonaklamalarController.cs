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

    /// <summary>
    /// Konaklama kaydının var olduğunu ve (misafir rolündeyse) çağıran kişiye ait olduğunu doğrular.
    /// Sorun varsa döndürülecek yanıtı verir, sorun yoksa null döner.
    /// </summary>
    private async Task<IActionResult?> KonaklamaErisimKontrolAsync(int konaklamaId)
    {
        var sahipId = await _service.GetMisafirIdByKonaklamaAsync(konaklamaId);
        if (sahipId is null)
            return NotFound(new { hata = "Konaklama bulunamadı." });

        if (User.GetRol() == "misafir" && User.GetMisafirId() != sahipId)
            return Forbid();

        return null;
    }

   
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

 
    [HttpPost("checkin")]
    [Authorize(Roles = "resepsiyon,yonetici")]
    public async Task<IActionResult> CheckIn([FromBody] CheckInRequest req)
    {
        var personelId = User.GetPersonelId()
            ?? throw new UnauthorizedAccessException("Token içinde personel kimliği bulunamadı.");
        var id = await _service.CheckInAsync(req.RezervasyonID, personelId);
        return Created(string.Empty, new { konaklamaId = id, mesaj = "Check-in tamamlandı, oda durumu 'dolu' olarak güncellendi." });
    }

    [HttpGet("{konaklamaId:int}/hizmetler")]
    public async Task<IActionResult> GetHizmetler(int konaklamaId)
    {
        var engel = await KonaklamaErisimKontrolAsync(konaklamaId);
        if (engel is not null) return engel;
        return Ok(await _service.GetHizmetlerAsync(konaklamaId));
    }

    [HttpPost("{konaklamaId:int}/hizmet")]
    [Authorize(Roles = "resepsiyon,yonetici")]
    public async Task<IActionResult> AddHizmet(int konaklamaId, [FromBody] KonaklamaHizmetiRequest req)
    {
        var id = await _service.AddHizmetAsync(konaklamaId, req);
        return Created(string.Empty, new { konaklamaHizmetiId = id, mesaj = "Ek hizmet eklendi." });
    }

    
    [HttpGet("{konaklamaId:int}/tutar")]
    public async Task<IActionResult> GetToplamTutar(int konaklamaId)
    {
        var engel = await KonaklamaErisimKontrolAsync(konaklamaId);
        if (engel is not null) return engel;
        var toplam = await _service.GetToplamTutarAsync(konaklamaId);
        return Ok(new { konaklamaId, toplamTutar = toplam });
    }

    [HttpGet("{konaklamaId:int}/odemeler")]
    public async Task<IActionResult> GetOdemeler(int konaklamaId)
    {
        var engel = await KonaklamaErisimKontrolAsync(konaklamaId);
        if (engel is not null) return engel;
        return Ok(await _service.GetOdemelerAsync(konaklamaId));
    }

    [HttpPost("odeme")]
    [Authorize(Roles = "resepsiyon,yonetici")]
    public async Task<IActionResult> AddOdeme([FromBody] OdemeRequest req)
    {
        var id = await _service.AddOdemeAsync(req);
        return Created(string.Empty, new { odemeId = id, mesaj = "Kısmi ödeme kaydedildi." });
    }

  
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

    
    [HttpGet("aylik")]
    public async Task<IActionResult> GetAylikRapor([FromQuery] int yil, [FromQuery] int ay)
    {
        if (ay < 1 || ay > 12)
            return BadRequest(new { hata = "Ay 1 ile 12 arasında olmalıdır.", durumKodu = 400 });
        if (yil < 2000 || yil > 2100)
            return BadRequest(new { hata = "Yıl geçersiz (2000-2100).", durumKodu = 400 });
        return Ok(await _service.GetAylikRaporAsync(yil, ay));
    }

   
    [HttpGet("yillik-grafik")]
    public async Task<IActionResult> GetYillikGrafik([FromQuery] int yil) =>
        Ok(await _service.GetYillikGrafikAsync(yil));

   
    [HttpGet("loglar")]
    public async Task<IActionResult> GetLoglar([FromQuery] int limit = 100)
    {
        if (limit < 1 || limit > 500)
            return BadRequest(new { hata = "limit 1 ile 500 arasında olmalıdır.", durumKodu = 400 });
        return Ok(await _service.GetIslemLoglariAsync(limit));
    }

  
    [HttpGet("bildirimler")]
    public IActionResult GetBildirimler() => Ok(_service.GetBildirimler());
}
