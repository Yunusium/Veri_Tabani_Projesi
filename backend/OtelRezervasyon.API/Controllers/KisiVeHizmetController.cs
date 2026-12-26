using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OtelRezervasyon.API.DTOs;
using OtelRezervasyon.API.Services;

namespace OtelRezervasyon.API.Controllers;

[ApiController]
[Route("api/ek-hizmetler")]
public class EkHizmetlerController : ControllerBase
{
    private readonly OtelYonetimService _service;

    public EkHizmetlerController(OtelYonetimService service) => _service = service;

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetEkHizmetlerAsync());

    [HttpPost]
    [Authorize(Roles = "yonetici")]
    public async Task<IActionResult> Create([FromBody] EkHizmetRequest req)
    {
        var id = await _service.CreateEkHizmetAsync(req);
        return CreatedAtAction(nameof(GetAll), new { id }, new { ekHizmetId = id });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "yonetici")]
    public async Task<IActionResult> Update(int id, [FromBody] EkHizmetRequest req)
    {
        if (!await _service.UpdateEkHizmetAsync(id, req)) return NotFound();
        return Ok(new { mesaj = "Ek hizmet güncellendi." });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "yonetici")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _service.DeleteEkHizmetAsync(id)) return NotFound();
        return Ok(new { mesaj = "Ek hizmet silindi." });
    }
}

[ApiController]
[Route("api/personel")]
[Authorize(Roles = "yonetici,resepsiyon")]
public class PersonelController : ControllerBase
{
    private readonly OtelYonetimService _service;

    public PersonelController(OtelYonetimService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetPersonellerAsync());

    [HttpPost]
    [Authorize(Roles = "yonetici")]
    public async Task<IActionResult> Create([FromBody] PersonelRequest req)
    {
        var id = await _service.CreatePersonelAsync(req);
        return CreatedAtAction(nameof(GetAll), new { id }, new { personelId = id });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "yonetici")]
    public async Task<IActionResult> Update(int id, [FromBody] PersonelRequest req)
    {
        if (!await _service.UpdatePersonelAsync(id, req)) return NotFound();
        return Ok(new { mesaj = "Personel güncellendi." });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "yonetici")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _service.DeletePersonelAsync(id)) return NotFound();
        return Ok(new { mesaj = "Personel silindi." });
    }
}

[ApiController]
[Route("api/misafirler")]
[Authorize]
public class MisafirlerController : ControllerBase
{
    private readonly OtelYonetimService _service;

    public MisafirlerController(OtelYonetimService service) => _service = service;

  
    [HttpGet]
    [Authorize(Roles = "resepsiyon,yonetici")]
    public async Task<IActionResult> GetAll()
    {
        var liste = await _service.GetMisafirlerAsync();
        foreach (var m in liste)
            m.KimlikNo = KimlikMaskele(m.KimlikNo);
        return Ok(liste);
    }

    [HttpGet("me")]
    [Authorize(Roles = "misafir")]
    public async Task<IActionResult> GetMe()
    {
        var misafirId = User.GetMisafirId();
        if (!misafirId.HasValue) return NotFound();
        var m = await _service.GetMisafirByIdAsync(misafirId.Value);
        return m is null ? NotFound() : Ok(m);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "resepsiyon,yonetici")]
    public async Task<IActionResult> Update(int id, [FromBody] MisafirUpdateRequest req)
    {
        if (!await _service.UpdateMisafirAsync(id, req)) return NotFound();
        return Ok(new { mesaj = "Misafir güncellendi." });
    }

    private static string KimlikMaskele(string? kimlik)
    {
        if (string.IsNullOrEmpty(kimlik)) return string.Empty;
        if (kimlik.Length <= 5) return new string('*', kimlik.Length);
        return kimlik[..3] + new string('*', kimlik.Length - 5) + kimlik[^2..];
    }
}

[ApiController]
[Route("api/temizlik")]
[Authorize(Roles = "resepsiyon,yonetici")]
public class TemizlikController : ControllerBase
{
    private readonly OtelYonetimService _service;

    public TemizlikController(OtelYonetimService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetTemizlikKayitlariAsync());

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] TemizlikCreateRequest req)
    {
        var id = await _service.CreateTemizlikKaydiAsync(req);
        return CreatedAtAction(nameof(GetAll), new { id }, new { temizlikKaydiId = id });
    }

    [HttpPut("{id:int}/tamamla")]
    public async Task<IActionResult> Complete(int id)
    {
        if (!await _service.CompleteTemizlikAsync(id)) return NotFound();
        return Ok(new { mesaj = "Temizlik tamamlandı ve oda boş durumuna alındı." });
    }
}
