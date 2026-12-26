using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OtelRezervasyon.API.Repositories;

namespace OtelRezervasyon.API.Controllers;

public record GisheMisafirRequest(
    [Required, MinLength(2)] string Ad,
    [Required, MinLength(2)] string Soyad,
    [Required, StringLength(11, MinimumLength = 11)] string KimlikNo,
    string? Telefon,
    [Required, EmailAddress] string Eposta,
    DateTime? DogumTarihi
);

[ApiController]
[Route("api/misafirler/gise")]
[Authorize(Roles = "resepsiyon,yonetici")]
public class MisafirGisheController : ControllerBase
{
    private readonly MisafirGisheRepository _repo;

    public MisafirGisheController(MisafirGisheRepository repo) => _repo = repo;

    /// <summary>Hesabı olmayan misafiri gişeden kaydeder (yalnızca Misafir kaydı).</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] GisheMisafirRequest req)
    {
        var id = await _repo.CreateMisafirAsync(req);
        return Created(string.Empty, new { misafirId = id, mesaj = "Misafir kaydedildi." });
    }
}
