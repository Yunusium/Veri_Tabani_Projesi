using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OtelRezervasyon.API.DTOs;
using OtelRezervasyon.API.Services;

namespace OtelRezervasyon.API.Controllers;

[ApiController]
[Route("api/oda-tipleri")]
public class OdaTipleriController : ControllerBase
{
    private readonly OtelYonetimService _service;

    public OdaTipleriController(OtelYonetimService service) => _service = service;

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetOdaTipleriAsync());

    [HttpPost]
    [Authorize(Roles = "yonetici")]
    public async Task<IActionResult> Create([FromBody] OdaTipiRequest req)
    {
        var id = await _service.CreateOdaTipiAsync(req);
        return CreatedAtAction(nameof(GetAll), new { id }, new { odaTipiId = id });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "yonetici")]
    public async Task<IActionResult> Update(int id, [FromBody] OdaTipiRequest req)
    {
        if (!await _service.UpdateOdaTipiAsync(id, req)) return NotFound();
        return Ok(new { mesaj = "Oda tipi güncellendi." });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "yonetici")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _service.DeleteOdaTipiAsync(id)) return NotFound();
        return Ok(new { mesaj = "Oda tipi silindi." });
    }
}

[ApiController]
[Route("api/odalar")]
public class OdalarController : ControllerBase
{
    private readonly OtelYonetimService _service;
    private readonly RezervasyonService _rezService;

    public OdalarController(OtelYonetimService service, RezervasyonService rezService)
    {
        _service = service;
        _rezService = rezService;
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetOdalarAsync());

    /// <summary>VIEW (v_oda_durumu): Oda bazında güncel durum ve son temizlik tarihini getirir.</summary>
    [HttpGet("durum-ozeti")]
    [Authorize(Roles = "resepsiyon,yonetici")]
    public async Task<IActionResult> GetDurumOzeti() => Ok(await _service.GetOdaDurumuViewAsync());

    /// <summary>STORED PROCEDURE (sp_bos_odalar): Tarih aralığı ve oda tipine göre müsait odaları + sezon fiyatını getirir.</summary>
    [HttpGet("bos")]
    [AllowAnonymous]
    public async Task<IActionResult> GetBosOdalar(
        [FromQuery] DateTime giris,
        [FromQuery] DateTime cikis,
        [FromQuery] int? odaTipiId = null)
    {
        var result = await _rezService.GetBosOdalarAsync(giris, cikis, odaTipiId);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "yonetici")]
    public async Task<IActionResult> Create([FromBody] OdaRequest req)
    {
        var id = await _service.CreateOdaAsync(req);
        return CreatedAtAction(nameof(GetAll), new { id }, new { odaId = id });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "yonetici")]
    public async Task<IActionResult> Update(int id, [FromBody] OdaRequest req)
    {
        if (!await _service.UpdateOdaAsync(id, req)) return NotFound();
        return Ok(new { mesaj = "Oda güncellendi." });
    }

    [HttpPut("{id:int}/durum")]
    [Authorize(Roles = "resepsiyon,yonetici")]
    public async Task<IActionResult> UpdateDurum(int id, [FromBody] OdaDurumRequest req)
    {
        if (!await _service.UpdateOdaDurumAsync(id, req.Durum)) return NotFound();
        return Ok(new { mesaj = "Oda durumu güncellendi." });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "yonetici")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _service.DeleteOdaAsync(id)) return NotFound();
        return Ok(new { mesaj = "Oda silindi." });
    }
}

[ApiController]
[Route("api/sezon-fiyatlari")]
public class SezonFiyatlariController : ControllerBase
{
    private readonly OtelYonetimService _service;

    public SezonFiyatlariController(OtelYonetimService service) => _service = service;

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetSezonFiyatlariAsync());

    [HttpPost]
    [Authorize(Roles = "yonetici")]
    public async Task<IActionResult> Create([FromBody] SezonFiyatiRequest req)
    {
        var id = await _service.CreateSezonFiyatiAsync(req);
        return CreatedAtAction(nameof(GetAll), new { id }, new { sezonFiyatiId = id });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "yonetici")]
    public async Task<IActionResult> Update(int id, [FromBody] SezonFiyatiRequest req)
    {
        if (!await _service.UpdateSezonFiyatiAsync(id, req)) return NotFound();
        return Ok(new { mesaj = "Sezon fiyatı güncellendi." });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "yonetici")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _service.DeleteSezonFiyatiAsync(id)) return NotFound();
        return Ok(new { mesaj = "Sezon fiyatı silindi." });
    }
}
