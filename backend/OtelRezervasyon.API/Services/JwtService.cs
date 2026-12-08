using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using OtelRezervasyon.API.Entities;

namespace OtelRezervasyon.API.Services;

public class JwtService
{
    private readonly IConfiguration _config;

    public JwtService(IConfiguration config) => _config = config;

    public string GenerateToken(Kullanici user, string? adSoyad)
    {
        var key = _config["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key tanımlı değil.");
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.KullaniciID.ToString()),
            new(ClaimTypes.Name, user.KullaniciAdi),
            new(ClaimTypes.Role, user.Rol)
        };

        if (user.MisafirID.HasValue)
            claims.Add(new("MisafirID", user.MisafirID.Value.ToString()));
        if (user.PersonelID.HasValue)
            claims.Add(new("PersonelID", user.PersonelID.Value.ToString()));
        if (!string.IsNullOrWhiteSpace(adSoyad))
            claims.Add(new("AdSoyad", adSoyad));

        var expireMinutes = _config.GetValue<int>("Jwt:ExpireMinutes", 480);
        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expireMinutes),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
