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
    public async Task<IActionResult> GetAylikRapor([FromQuery] int yil, [FromQuery] int ay) =>
        Ok(await _service.GetAylikRaporAsync(yil, ay));

   
    [HttpGet("yillik-grafik")]
    public async Task<IActionResult> GetYillikGrafik([FromQuery] int yil) =>
        Ok(await _service.GetYillikGrafikAsync(yil));

   
    [HttpGet("loglar")]
    public async Task<IActionResult> GetLoglar([FromQuery] int limit = 100) =>
        Ok(await _service.GetIslemLoglariAsync(limit));

  
    [HttpGet("bildirimler")]
    public IActionResult GetBildirimler() => Ok(_service.GetBildirimler());
}
