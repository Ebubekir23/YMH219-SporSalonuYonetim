# Yapay Zeka Destekli Spor Salonu Yönetim ve Kişisel Antrenman Sistemi

Nesne Tabanlı Programlama (YMH 219) dönem projesi. Spor salonunun üye, üyelik paketi, ödeme, antrenör, grup dersi, vücut ölçümü ve giriş kayıtlarını yöneten; yapay zekâ ile üyeye özel antrenman programı öneren bir Windows Forms uygulaması.

![Özet ekranı](docs/ekranlar/01_ozet.png)

## Özellikler

- Üye, antrenör, paket ve grup dersi kayıtları: ekleme, düzenleme, silme, arama
- Paket satışı, taksitli ödeme alma, kalan borcun takibi
- Üyelik kontrolüyle salona giriş / çıkış
- Kontenjan ve saat çakışması kontrolüyle derse kayıt
- Vücut ölçümleri, vücut kitle indeksi ve gelişim grafiği
- Yapay zekâ ile üyeye özel antrenman programı
- Raporlar: aylık gelir, borçlu üyeler, bitecek / biten üyelikler, ders doluluğu, saatlik yoğunluk
- Listeleri ve raporları Excel ve PDF olarak kaydetme
- Açık ve koyu tema

## Ekran Görüntüleri

| | |
|---|---|
| ![Üyeler](docs/ekranlar/02_uyeler.png) Üyeler | ![Üyelik ve ödeme](docs/ekranlar/04_uyelik_odeme.png) Üyelik ve ödeme |
| ![Grup dersleri](docs/ekranlar/10_grup_dersleri.png) Grup dersleri | ![Ölçümler](docs/ekranlar/14_olcumler.png) Ölçümler |
| ![Yapay zekâ programı](docs/ekranlar/16_yapay_zeka.png) Yapay zekâ programı | ![Aylık gelir raporu](docs/ekranlar/17_rapor_aylik_gelir.png) Aylık gelir raporu |
| ![PDF çıktısı](docs/ekranlar/pdf_uyelikler.png) PDF çıktısı | ![Koyu tema](docs/ekranlar/23_koyu_tema.png) Koyu tema |

Bütün ekranlar [docs/ekranlar](docs/ekranlar) klasöründedir.

## Kullanılan Teknolojiler

- C# / .NET 10, Visual Studio 2026
- Arayüz: Windows Forms + DevExpress WinForms 26.1.7 (Ribbon, Grid, Chart; deneme sürümü)
- Veritabanı: PostgreSQL 17 (Docker), Entity Framework Core 10 + Npgsql
- Yapay zekâ: Google Gemini API (`gemini-3.5-flash-lite`, REST `generateContent`)

## Proje Yapısı

| Proje | Görevi |
|---|---|
| `SporSalonu.Core` | Varlık sınıfları (`Uye`, `Antrenor`, `Uyelik`, `Odeme`...) ve enum'lar; başka katmana bağımlı değildir |
| `SporSalonu.Core` → `Arayuzler`, `Istisnalar` | Generic `IRepository<T>` arayüzü ve özel hata sınıfları (`DogrulamaHatasi`, `IsKuraliHatasi`, `KayitBulunamadiHatasi`) |
| `SporSalonu.Data` | `SporSalonuDbContext`, tablo yapılandırmaları, migration'lar (`Gocler`), repository sınıfları (`Depolar`) |
| `SporSalonu.Business` | İş kuralları: `UyeServisi`, `UyelikServisi`, `GirisServisi`, `AntrenorServisi`, `GrupDersiServisi`, `OlcumServisi`, `PaketServisi`, `RaporServisi` ve girdi doğrulama (`Dogrulayici`) |
| `SporSalonu.Business` → `YapayZeka` | `GeminiIstemcisi` (Gemini REST API) ve `AntrenmanProgramiServisi` (kişisel program üretme ve kaydetme) |
| `SporSalonu.UI` | DevExpress ekranları. Liste ekranları soyut `ListeEkrani`, kayıt pencereleri soyut `KayitFormu`, raporlar soyut `RaporTanimi` sınıfından türer |
| `SporSalonu.Tests` | xUnit testleri (ayrı `sporsalonu_test` veritabanında çalışır) |

## İş Kuralları

- Telefon numarası `05XXXXXXXXX` biçimine getirilir; aynı numarayla ikinci üye kaydedilemez.
- 14 yaşından küçükler üye olamaz.
- Pasif üyeye paket satılamaz; devam eden üyeliği olan üyeye satılan paket, eski üyeliğin bittiği günün ertesinde başlar.
- Paket fiyatı değişince satılmış üyeliklerin fiyatı değişmez. Satılmış paket silinemez, satıştan kaldırılır.
- Ödemeler taksitli alınabilir, toplam ödeme paket fiyatını geçemez.
- Salona yalnızca geçerli üyeliği olan aktif üyeler girebilir; içerideki üye çıkış yapmadan tekrar giriş yapamaz.
- Üyelik geçmişi olan üye silinemez, pasif yapılır.
- Grup dersleri 06:00 – 23:00 arasında olmalı; bir antrenörün aynı saatte iki dersi olamaz. Dersi olan antrenör silinemez.
- Derse yalnızca geçerli üyeliği olan üyeler kaydolabilir; kontenjan dolunca kayıt alınmaz, üyenin aynı saatteki iki derse kaydı olamaz.
- Bir üye için günde tek ölçüm girilir; ölçüm geçmişinden kilo ve yağ oranı değişimi ile vücut kitle indeksi hesaplanır.

## Diyagramlar

Katmanların sınıf diyagramı:

![Sınıf diyagramı](docs/diyagramlar/sinif_katmanlar.png)

Diğerleri: [varlık sınıfları](docs/diyagramlar/sinif_varliklar.png), [arayüz sınıfları](docs/diyagramlar/sinif_arayuz.png), [use-case](docs/diyagramlar/use_case.png), [aktivite](docs/diyagramlar/aktivite_paket_satisi.png), [sıralama](docs/diyagramlar/sequence_yapay_zeka.png), [etkileşim](docs/diyagramlar/etkilesim_ders_kaydi.png), [Gantt](docs/diyagramlar/gantt.png)

## Veritabanı Tasarımı

![ER diyagramı](docs/diyagramlar/er_diyagrami.png)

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

Gereksinimler: Windows, .NET 10 SDK, Docker Desktop, DevExpress WinForms 26.1 (30 günlük deneme sürümü yeterli), `dotnet-ef` aracı (`dotnet tool install -g dotnet-ef --version 10.0.15`).

1. `.env.ornek` dosyasını `.env` adıyla kopyalayıp bir parola yazın.
2. `appsettings.ornek.json` dosyasını `appsettings.json` adıyla kopyalayıp aynı parolayı bağlantı dizesine, [Google AI Studio](https://aistudio.google.com/apikey)'dan alınan Gemini anahtarını da `Gemini:ApiKey` alanına yazın.
3. Veritabanını başlatın ve tabloları oluşturun:

```bash
docker compose up -d
```

```bash
dotnet ef database update --project SporSalonu.Data --startup-project SporSalonu.Data
```

4. Programı çalıştırın (Visual Studio'da `SporSalonu.UI` başlangıç projesi seçilip F5 ile de açılır):

```bash
dotnet run --project SporSalonu.UI
```

İlk açılışta veritabanı boştur. **Araçlar > Örnek veri yükle** düğmesi deneme için üyeler, üyelikler, ödemeler, dersler ve ölçümler ekler.

Kurulum dosyası (.exe) paylaşılmamıştır, çünkü DevExpress deneme lisansı programın dağıtılmasına izin vermez. Aynı nedenle PDF çıktılarının altında DevExpress deneme sürümü yazısı görünür.

Testleri çalıştırmak için (veritabanı container'ı açık olmalı):

```bash
dotnet test
```

`.env` ve `appsettings.json` dosyaları parola ve API anahtarı içerdiği için repoya yüklenmez.

## Proje Raporu

[PDF](docs/rapor/250541051_NTP_Proje_Raporu.pdf) · [Word](docs/rapor/250541051_NTP_Proje_Raporu.docx)

## Geliştirici

Ebubekir Yılmaz – 250541051
