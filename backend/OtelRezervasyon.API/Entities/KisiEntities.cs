namespace OtelRezervasyon.API.Entities;

public class Misafir
{
    public int MisafirID { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Soyad { get; set; } = string.Empty;
    public string KimlikNo { get; set; } = string.Empty;
    public string? Telefon { get; set; }
    public string Eposta { get; set; } = string.Empty;
    public DateTime? DogumTarihi { get; set; }
}

public class Personel
{
    public int PersonelID { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Soyad { get; set; } = string.Empty;
    public string Gorev { get; set; } = string.Empty;
    public DateTime IseGirisTarihi { get; set; }
}

public class Kullanici
{
    public int KullaniciID { get; set; }
    public int? MisafirID { get; set; }
    public int? PersonelID { get; set; }
    public string KullaniciAdi { get; set; } = string.Empty;
    public string SifreHash { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
}
