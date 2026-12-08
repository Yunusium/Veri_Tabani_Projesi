namespace OtelRezervasyon.API.Entities;

public class Rezervasyon
{
    public int RezervasyonID { get; set; }
    public int MisafirID { get; set; }
    public int OdaID { get; set; }
    public DateTime GirisTarihi { get; set; }
    public DateTime CikisTarihi { get; set; }
    public int KisiSayisi { get; set; }
    public string Durum { get; set; } = "beklemede";
    public DateTime OlusturmaTarihi { get; set; }
    public string? MisafirAdSoyad { get; set; }
    public string? OdaNo { get; set; }
    public string? TipAdi { get; set; }
    public int? KonaklamaID { get; set; }
}

public class Konaklama
{
    public int KonaklamaID { get; set; }
    public int RezervasyonID { get; set; }
    public int PersonelID { get; set; }
    public DateTime GercekGiris { get; set; }
    public DateTime? GercekCikis { get; set; }
    public string? MisafirAdSoyad { get; set; }
    public string? OdaNo { get; set; }
    public string? TipAdi { get; set; }
    public string? PersonelAdSoyad { get; set; }
    public DateTime? PlanlananGiris { get; set; }
    public DateTime? PlanlananCikis { get; set; }
    public decimal? HesaplananTutar { get; set; }
    public decimal? OdenenTutar { get; set; }
}

public class EkHizmet
{
    public int EkHizmetID { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public decimal BirimFiyat { get; set; }
}

public class KonaklamaHizmeti
{
    public int KonaklamaHizmetiID { get; set; }
    public int KonaklamaID { get; set; }
    public int EkHizmetID { get; set; }
    public int Adet { get; set; }
    public DateTime Tarih { get; set; }
    public string? HizmetAdi { get; set; }
    public decimal? BirimFiyat { get; set; }
}

public class Odeme
{
    public int OdemeID { get; set; }
    public int KonaklamaID { get; set; }
    public decimal Tutar { get; set; }
    public string OdemeTuru { get; set; } = string.Empty;
    public DateTime OdemeTarihi { get; set; }
}

public class TemizlikKaydi
{
    public int TemizlikKaydiID { get; set; }
    public int OdaID { get; set; }
    public int PersonelID { get; set; }
    public DateTime Tarih { get; set; }
    public string Durum { get; set; } = "bekliyor";
    public string? OdaNo { get; set; }
    public string? PersonelAdSoyad { get; set; }
}

public class IslemLog
{
    public int IslemLogID { get; set; }
    public string TabloAdi { get; set; } = string.Empty;
    public string IslemTuru { get; set; } = string.Empty;
    public int KayitID { get; set; }
    public string? EskiDeger { get; set; }
    public string? YeniDeger { get; set; }
    public DateTime IslemZamani { get; set; }
}
