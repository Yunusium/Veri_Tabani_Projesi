namespace OtelRezervasyon.API.Entities;

public class OdaTipi
{
    public int OdaTipiID { get; set; }
    public string TipAdi { get; set; } = string.Empty;
    public int Kapasite { get; set; }
    public string? Aciklama { get; set; }
    public decimal TemelFiyat { get; set; }
}

public class Oda
{
    public int OdaID { get; set; }
    public int OdaTipiID { get; set; }
    public string OdaNo { get; set; } = string.Empty;
    public int Kat { get; set; }
    public string Durum { get; set; } = "bos";
    public string? TipAdi { get; set; }
    public int? Kapasite { get; set; }
    public decimal? TemelFiyat { get; set; }
}

public class SezonFiyati
{
    public int SezonFiyatiID { get; set; }
    public int OdaTipiID { get; set; }
    public DateTime BaslangicTarihi { get; set; }
    public DateTime BitisTarihi { get; set; }
    public decimal GecelikFiyat { get; set; }
    public string? TipAdi { get; set; }
}
