using System.ComponentModel.DataAnnotations;

namespace OtelRezervasyon.API.DTOs;

public record LoginRequest(
    [Required] string KullaniciAdi,
    [Required] string Sifre
);

public record RegisterMisafirRequest(
    [Required] string Ad,
    [Required] string Soyad,
    [Required] string KimlikNo,
    string? Telefon,
    [Required, EmailAddress] string Eposta,
    DateTime? DogumTarihi,
    [Required] string KullaniciAdi,
    [Required, MinLength(6)] string Sifre
);

public record AuthResponse(
    string Token,
    int KullaniciID,
    string KullaniciAdi,
    string Rol,
    int? MisafirID,
    int? PersonelID,
    string? AdSoyad
);

public record OdaTipiRequest(
    [Required] string TipAdi,
    [Range(1, 20)] int Kapasite,
    string? Aciklama,
    [Range(0, 1000000)] decimal TemelFiyat
);

public record OdaRequest(
    [Range(1, int.MaxValue)] int OdaTipiID,
    [Required] string OdaNo,
    int Kat,
    string Durum = "bos"
);

public record OdaDurumRequest([Required] string Durum);

public record SezonFiyatiRequest(
    [Range(1, int.MaxValue)] int OdaTipiID,
    DateTime BaslangicTarihi,
    DateTime BitisTarihi,
    [Range(1, 1000000)] decimal GecelikFiyat
);

public record EkHizmetRequest(
    [Required] string HizmetAdi,
    [Range(0, 1000000)] decimal BirimFiyat
);

public record PersonelRequest(
    [Required] string Ad,
    [Required] string Soyad,
    [Required] string Gorev,
    DateTime IseGirisTarihi,
    [MinLength(3)] string? KullaniciAdi = null,
    [MinLength(6)] string? Sifre = null
);

public record MisafirUpdateRequest(
    [Required] string Ad,
    [Required] string Soyad,
    string? Telefon,
    [Required, EmailAddress] string Eposta,
    DateTime? DogumTarihi
);

public record RezervasyonCreateRequest(
    int? MisafirID,
    [Range(1, int.MaxValue)] int OdaID,
    DateTime GirisTarihi,
    DateTime CikisTarihi,
    [Range(1, 20)] int KisiSayisi,
    string? Durum = null
);

public record RezervasyonUpdateRequest(
    [Range(1, int.MaxValue)] int OdaID,
    DateTime GirisTarihi,
    DateTime CikisTarihi,
    [Range(1, 20)] int KisiSayisi,
    [Required] string Durum
);

// Check-in yapan personel yalnızca JWT'den alınır; istek gövdesinde personel kimliği yoktur.
public record CheckInRequest(
    [Range(1, int.MaxValue)] int RezervasyonID
);

public record KonaklamaHizmetiRequest(
    [Range(1, int.MaxValue)] int EkHizmetID,
    [Range(1, 100)] int Adet = 1,
    DateTime? Tarih = null
);

public record OdemeRequest(
    [Range(1, int.MaxValue)] int KonaklamaID,
    [Range(0.01, 10000000)] decimal Tutar,
    [Required] string OdemeTuru
);

public record CheckOutRequest(
    [Range(1, int.MaxValue)] int RezervasyonID,
    [Required] string OdemeTuru
);

public record TemizlikCreateRequest(
    [Range(1, int.MaxValue)] int OdaID,
    [Range(1, int.MaxValue)] int PersonelID,
    string Durum = "bekliyor"
);

public record TemizlikDurumRequest([Required] string Durum);
