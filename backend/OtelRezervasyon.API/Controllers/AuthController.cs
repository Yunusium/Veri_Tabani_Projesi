using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OtelRezervasyon.API.DTOs;
using OtelRezervasyon.API.Services;

namespace OtelRezervasyon.API.Controllers;

internal static class ClaimsPrincipalExtensions
{
    public static string GetRol(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    public static int? GetMisafirId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue("MisafirID"), out var id) ? id : null;

    public static int? GetPersonelId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue("PersonelID"), out var id) ? id : null;
}

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;

    public AuthController(AuthService auth) => _auth = auth;

    /// <summary>Kullanıcı girişi (JWT Token döner).</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest req)
    {
        var res = await _auth.LoginAsync(req);
        return Ok(res);
    }

    /// <summary>Yeni misafir kaydı oluşturur ve JWT Token döner.</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterMisafirRequest req)
    {
        var res = await _auth.RegisterMisafirAsync(req);
        return Created(string.Empty, res);
    }

    /// <summary>Oturum açmış kullanıcının token bilgilerini döner.</summary>
    [HttpGet("me")]
    [Authorize]
    public IActionResult Me()
    {
        return Ok(new
        {
            kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier),
            kullaniciAdi = User.Identity?.Name,
            rol = User.GetRol(),
            misafirId = User.GetMisafirId(),
            personelId = User.GetPersonelId(),
            adSoyad = User.FindFirstValue("AdSoyad")
        });
    }
}
