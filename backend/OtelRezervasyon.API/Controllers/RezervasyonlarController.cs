using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OtelRezervasyon.API.DTOs;
using OtelRezervasyon.API.Services;

namespace OtelRezervasyon.API.Controllers;

[ApiController]
[Route("api/rezervasyonlar")]
[Authorize]
public class RezervasyonlarController : ControllerBase
{
    private readonly RezervasyonService _service;

    public RezervasyonlarController(RezervasyonService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (User.GetRol() == "misafir")
        {
            var misafirId = User.GetMisafirId();
            if (!misafirId.HasValue) return Forbid();
            return Ok(await _service.GetRezervasyonlarAsync(misafirId.Value));
        }
        return Ok(await _service.GetRezervasyonlarAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var rez = await _service.GetByIdAsync(id);
        if (rez is null) return NotFound();
        if (User.GetRol() == "misafir" && rez.MisafirID != User.GetMisafirId()) return Forbid();
        return Ok(rez);
    }

    /// <summary>Yeni rezervasyon oluşturur (Çakışma kontrolü MySQL TRIGGER ile yapılır).</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] RezervasyonCreateRequest req)
    {
        var rol = User.GetRol();
        int misafirId;
        if (rol == "misafir")
        {
            var tokenMisafirId = User.GetMisafirId();
            if (!tokenMisafirId.HasValue) return Forbid();
            misafirId = tokenMisafirId.Value;
        }
        else
        {
            if (!req.MisafirID.HasValue || req.MisafirID.Value <= 0)
                return BadRequest(new { hata = "MisafirID zorunludur." });
            misafirId = req.MisafirID.Value;
        }

        var id = await _service.CreateAsync(misafirId, req, rol);
        return CreatedAtAction(nameof(GetById), new { id }, new { rezervasyonId = id, mesaj = "Rezervasyon oluşturuldu." });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "resepsiyon,yonetici")]
    public async Task<IActionResult> Update(int id, [FromBody] RezervasyonUpdateRequest req)
    {
        if (!await _service.UpdateAsync(id, req)) return NotFound();
        return Ok(new { mesaj = "Rezervasyon güncellendi." });
    }

    [HttpPut("{id:int}/iptal")]
    public async Task<IActionResult> Cancel(int id)
    {
        var ok = await _service.CancelAsync(id, User.GetMisafirId(), User.GetRol());
        if (!ok) return BadRequest(new { hata = "Rezervasyon iptal edilebilir durumda değil." });
        return Ok(new { mesaj = "Rezervasyon iptal edildi." });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "yonetici")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _service.DeleteAsync(id)) return NotFound();
        return Ok(new { mesaj = "Rezervasyon silindi." });
    }
}
