# Otel Rezervasyon ve Konaklama Yönetim Sistemi

Veritabanı Yönetim Sistemleri dersi için hazırladığımız proje.
Yunus Emre Kurt - Melih Erdoğan

Bir otelin günlük işlerini yürütebileceği bir sistem yaptık. Misafir boş oda arayıp rezervasyon yapabiliyor, resepsiyon check-in, ödeme ve check-out işlemlerini yürütüyor, yönetici de raporlara bakabiliyor.

Veritabanı MySQL, arka taraf .NET 8. Arayüz düz HTML, CSS ve JavaScript. EF Core kullanmadık, sorguları MySqlConnector ile kendimiz yazdık; çünkü dersin asıl konusu olan prosedür, trigger ve view'ların doğrudan görünmesini istedik.

## Nasıl çalıştırılır

MySQL 8.0.16 veya üstü ile .NET 8 SDK gerekiyor.

Önce MySQL Workbench'te `sql` klasöründeki şu dosyaları sırayla çalıştırın:

1. `00_tam_kurulum.sql` (dikkat: varsa eski `OtelRezervasyon` veritabanını siler)
2. `04_duzeltmeler.sql`
3. `05_duzeltmeler.sql`
4. `06_duzeltmeler.sql`

Sonra `backend/OtelRezervasyon.API` klasöründeki `appsettings.Development.example.json` dosyasını kopyalayıp adını `appsettings.Development.json` yapın. İçine kendi MySQL şifrenizi ve en az 32 karakterlik bir JWT anahtarı yazın.

```
cd backend/OtelRezervasyon.API
dotnet run
```

Arayüz `http://localhost:5000`, Swagger ise `http://localhost:5000/swagger` adresinde açılıyor.

## Deneme hesapları

Hepsinin şifresi `Sifre123!`

- Yönetici: `hakan.yilmaz`
- Resepsiyon: `elif.aydin`
- Misafir: `misafir1` ... `misafir5`

## Veritabanında neler var

- Prosedürler: boş oda arama, konaklama tutarı hesaplama, aylık rapor ve check-out
- View'lar: bugünkü giriş/çıkışlar ve oda durumu
- Trigger'lar: aynı odaya çakışan rezervasyonu engelleme, oda durumunu güncelleme, işlem günlüğü tutma, sezon fiyatı ve personel kuralları
- Check-out tek transaction içinde yapılıyor, bir adım hata verirse hepsi geri alınıyor

`04_indeks_testi.sql` kuruluma dahil değil. İndeksin sorgu süresine etkisini ölçmek için kullandık.

## Testler

`postman` klasöründeki koleksiyonu Postman'e aktarıp çalıştırabilirsiniz. Uygulama açıkken giriş, rezervasyondan check-out'a kadar olan akış ve hata durumları sırayla deneniyor. Uçların tam listesi Swagger'da.

## Eksik bıraktıklarımız

- Kat görevlisinin giriş hesabı yok.
- Check-out sonrası temizlik kaydı elle açılıyor.
- Token yenileme yok, süresi dolunca tekrar giriş yapmak gerekiyor.
- E-postalar gerçekten gönderilmiyor, sadece listeleniyor.
- Aynı anda gelen iki rezervasyon isteği için kilitleme yapmadık.
