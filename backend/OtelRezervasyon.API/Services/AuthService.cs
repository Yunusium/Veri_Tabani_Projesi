using OtelRezervasyon.API.DTOs;
using OtelRezervasyon.API.Repositories;

namespace OtelRezervasyon.API.Services;

public class AuthService
{
    public const string DemoSifre = "Sifre123!";
    private readonly AuthRepository _repo;
    private readonly JwtService _jwt;

    public AuthService(AuthRepository repo, JwtService jwt)
    {
        _repo = repo;
        _jwt = jwt;
    }

    public async Task EnsureDemoPasswordsAsync()
    {
        var hash = BCrypt.Net.BCrypt.HashPassword(DemoSifre);
        await _repo.UpgradePlaceholderHashesAsync(hash);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest req)
    {
        var (user, adSoyad) = await _repo.GetByKullaniciAdiAsync(req.KullaniciAdi.Trim());
        if (user is null)
            throw new UnauthorizedAccessException("Kullanıcı adı veya şifre hatalı.");

        bool valid;
        if (user.SifreHash == "$2b$12$ORNEK_HASH_DEGISTIRIN")
        {
            valid = req.Sifre == DemoSifre;
            if (valid)
                await _repo.UpdatePasswordHashAsync(user.KullaniciID, BCrypt.Net.BCrypt.HashPassword(DemoSifre));
        }
        else
        {
            valid = BCrypt.Net.BCrypt.Verify(req.Sifre, user.SifreHash);
        }

        if (!valid)
            throw new UnauthorizedAccessException("Kullanıcı adı veya şifre hatalı.");

        var token = _jwt.GenerateToken(user, adSoyad);
        return new AuthResponse(token, user.KullaniciID, user.KullaniciAdi, user.Rol, user.MisafirID, user.PersonelID, adSoyad);
    }

    public async Task<AuthResponse> RegisterMisafirAsync(RegisterMisafirRequest req)
    {
        var hash = BCrypt.Net.BCrypt.HashPassword(req.Sifre);
        var (kullaniciId, misafirId) = await _repo.RegisterMisafirAsync(req, hash);

        var user = new Entities.Kullanici
        {
            KullaniciID = kullaniciId,
            MisafirID = misafirId,
            KullaniciAdi = req.KullaniciAdi.Trim(),
            Rol = "misafir"
        };
        var adSoyad = $"{req.Ad.Trim()} {req.Soyad.Trim()}";
        var token = _jwt.GenerateToken(user, adSoyad);
        return new AuthResponse(token, kullaniciId, user.KullaniciAdi, user.Rol, misafirId, null, adSoyad);
    }
}
