namespace OtelRezervasyon.API.Entities;

public class BosOdaResult
{
    public int OdaID { get; set; }
    public string OdaNo { get; set; } = string.Empty;
    public int Kat { get; set; }
    public int OdaTipiID { get; set; }
    public string TipAdi { get; set; } = string.Empty;
    public int Kapasite { get; set; }
    public decimal TemelFiyat { get; set; }
    public decimal TahminiToplamFiyat { get; set; }
}

public class BugunGirisCikisView
{
    public string Islem { get; set; } = string.Empty;
    public int RezervasyonID { get; set; }
    public string Misafir { get; set; } = string.Empty;
    public string OdaNo { get; set; } = string.Empty;
    public DateTime Tarih { get; set; }
}

public class OdaDurumuView
{
    public int OdaID { get; set; }
    public string OdaNo { get; set; } = string.Empty;
    public int Kat { get; set; }
    public string TipAdi { get; set; } = string.Empty;
    public string Durum { get; set; } = string.Empty;
    public DateTime? SonTemizlik { get; set; }
}

public class AylikRaporResult
{
    public int Yil { get; set; }
    public int Ay { get; set; }
    public int DoluGece { get; set; }
    public int KapasiteGece { get; set; }
    public decimal DolulukOrani { get; set; }
    public decimal Gelir { get; set; }
}

public class BildirimLog
{
    public int Id { get; set; }
    public string AliciEposta { get; set; } = string.Empty;
    public string Konu { get; set; } = string.Empty;
    public string Icerik { get; set; } = string.Empty;
    public string Durum { get; set; } = string.Empty;
    public DateTime GonderimZamani { get; set; }
}
