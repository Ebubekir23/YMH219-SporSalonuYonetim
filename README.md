# Yapay Zeka Destekli Spor Salonu Yönetim ve Kişisel Antrenman Sistemi

Nesne Tabanlı Programlama (YMH 219) dönem projesi. Spor salonunun üye, üyelik paketi, ödeme, antrenör, grup dersi, vücut ölçümü ve giriş kayıtlarını yöneten; yapay zekâ ile üyeye özel antrenman programı öneren bir Windows Forms uygulaması.

> Proje geliştirme aşamasındadır. Arayüz (DevExpress) sonraki adımlarda eklenecektir.

## Kullanılan Teknolojiler

- C# / .NET 10, Visual Studio 2026
- Arayüz: Windows Forms + DevExpress (eklenecek)
- Veritabanı: PostgreSQL 17 (Docker), Entity Framework Core 10 + Npgsql
- Yapay zekâ: Google Gemini API (`gemini-3.5-flash-lite`, REST `generateContent`)

## Proje Yapısı

| Proje | Görevi |
|---|---|
| `SporSalonu.Core` | Varlık sınıfları (`Uye`, `Antrenor`, `Uyelik`, `Odeme`...) ve enum'lar; başka katmana bağımlı değildir |
| `SporSalonu.Core` → `Arayuzler`, `Istisnalar` | Generic `IRepository<T>` arayüzü ve özel hata sınıfları (`DogrulamaHatasi`, `IsKuraliHatasi`, `KayitBulunamadiHatasi`) |
| `SporSalonu.Data` | `SporSalonuDbContext`, tablo yapılandırmaları, migration'lar (`Gocler`), repository sınıfları (`Depolar`) |
| `SporSalonu.Business` | İş kuralları: `UyeServisi`, `UyelikServisi`, `GirisServisi`, `AntrenorServisi`, `GrupDersiServisi`, `OlcumServisi` ve girdi doğrulama (`Dogrulayici`) |
| `SporSalonu.Business` → `YapayZeka` | `GeminiIstemcisi` (Gemini REST API) ve `AntrenmanProgramiServisi` (kişisel program üretme ve kaydetme) |
| `SporSalonu.Tests` | xUnit testleri (ayrı `sporsalonu_test` veritabanında çalışır) |

## İş Kuralları

- Telefon numarası `05XXXXXXXXX` biçimine getirilir; aynı numarayla ikinci üye kaydedilemez.
- 14 yaşından küçükler üye olamaz.
- Pasif üyeye paket satılamaz; devam eden üyeliği olan üyeye satılan paket, eski üyeliğin bittiği günün ertesinde başlar.
- Ödemeler taksitli alınabilir, toplam ödeme paket fiyatını geçemez.
- Salona yalnızca geçerli üyeliği olan aktif üyeler girebilir; içerideki üye çıkış yapmadan tekrar giriş yapamaz.
- Üyelik geçmişi olan üye silinemez, pasif yapılır.
- Grup dersleri 06:00 – 23:00 arasında olmalı; bir antrenörün aynı saatte iki dersi olamaz. Dersi olan antrenör silinemez.
- Derse yalnızca geçerli üyeliği olan üyeler kaydolabilir; kontenjan dolunca kayıt alınmaz, üyenin aynı saatteki iki derse kaydı olamaz.
- Bir üye için günde tek ölçüm girilir; ölçüm geçmişinden kilo ve yağ oranı değişimi ile vücut kitle indeksi hesaplanır.

## Veritabanı Tasarımı

| Tablo | Açıklama |
|---|---|
| `uyeler` | Üye bilgileri (telefon benzersiz) |
| `antrenorler` | Antrenör bilgileri |
| `uyelik_paketleri` | Satılan paketler (Aylık, 3 Aylık, 6 Aylık, Yıllık, Öğrenci) |
| `uyelikler` | Üyenin aldığı paket, başlangıç/bitiş tarihi ve satış fiyatı |
| `odemeler` | Bir üyeliğe yapılan ödemeler (taksit olabilir) |
| `grup_dersleri` | Haftalık grup dersleri ve kontenjanları |
| `ders_kayitlari` | Üye – grup dersi (çoka-çok) |
| `olcumler` | Kilo, yağ oranı, bel çevresi ölçümleri |
| `giris_kayitlari` | Salona giriş/çıkış saatleri |
| `antrenman_programlari` | Üyeye hazırlanan (veya yapay zekâ ile üretilen) programlar |

Veri bütünlüğü için benzersizlik, CHECK kısıtları (ör. bitiş tarihi ≥ başlangıç tarihi, ödeme > 0) ve silme kuralları (ödemesi olan üyelik silinemez) tanımlıdır.

## Yapay Zekâ ile Antrenman Programı

Görevli bir üye için hedef (kilo verme, kas kazanma, dayanıklılık, genel sağlık), deneyim seviyesi, haftalık gün sayısı, seans süresi ve isteğe bağlı bir not (ör. "sol dizinde ağrı var") seçer. `AntrenmanProgramiServisi` üyenin yaşını, cinsiyetini, boyunu ve ölçüm geçmişini (güncel kilo, VKİ, yağ oranı, kilo değişimi) bir isteme dönüştürüp Gemini'ye gönderir. Gelen program önce görevliye gösterilir, düzenlendikten sonra kaydedilir. Kayıtta programın yapay zekâyla mı yoksa elle mi hazırlandığı tutulur.

- **Gizlilik:** Yapay zekâya üyenin adı, soyadı, telefonu ve e-postası gönderilmez; bu testle de kontrol edilir.
- **Güvenlik:** Modelden teşhis koymaması, ilaç önermemesi ve belirtilen sağlık sorunları için güvenli alternatif vermesi istenir.
- **Hata yönetimi:** Anahtarın olmaması veya geçersiz olması, kota dolması, zaman aşımı, bağlantı yokluğu ve modelin cevabı engellemesi Türkçe mesajlarla bildirilir.
- **API anahtarı:** Kodda veya repoda yoktur; `appsettings.json` (repoya yüklenmez) içindeki `Gemini:ApiKey` alanından ya da `SPORSALONU_Gemini__ApiKey` ortam değişkeninden okunur. Anahtar istek adresine değil `x-goog-api-key` başlığına yazılır.

## Kurulum ve Çalıştırma

Gereksinimler: .NET 10 SDK, Docker Desktop, `dotnet-ef` aracı (`dotnet tool install -g dotnet-ef --version 10.0.15`).

1. `.env.ornek` dosyasını `.env` adıyla kopyalayıp bir parola yazın.
2. `appsettings.ornek.json` dosyasını `appsettings.json` adıyla kopyalayıp aynı parolayı bağlantı dizesine, [Google AI Studio](https://aistudio.google.com/apikey)'dan alınan Gemini anahtarını da `Gemini:ApiKey` alanına yazın.
3. Veritabanını başlatın ve tabloları oluşturun:

```bash
docker compose up -d
```

```bash
dotnet ef database update --project SporSalonu.Data --startup-project SporSalonu.Data
```

Testleri çalıştırmak için (veritabanı container'ı açık olmalı):

```bash
dotnet test
```

`.env` ve `appsettings.json` dosyaları parola ve API anahtarı içerdiği için repoya yüklenmez.

## Geliştirici

Ebubekir Yılmaz – 250541051
