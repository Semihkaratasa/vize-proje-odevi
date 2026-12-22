# Halı Saha Lig ve Fikstür Yönetim Sistemi (ASP.NET Core MVC)

Bu proje, ASP.NET Core MVC ve Entity Framework Core kullanılarak geliştirilmiş; **Soft Delete (Geçici Silme)**, **Admin Onayı Sonrası Belge Yükleme**, **Excel Dışa Aktarım**, **Dinamik PDF Raporlama**, **Karşılama Ekranı (Dashboard)** ve **Çoklu Kriterli Dinamik Filtreleme** modüllerini içeren kapsamlı bir lig ve takım başvuru yönetim uygulamasıdır.

---

## Temel Özellikler

1. **Karşılama Ekranı (Dashboard)**
   - Canlı veritabanı istatistikleri (Aktif Takım, Onaylı Takım, Bekleyen Başvuru, Oyuncu, Oynanan Maç, Çöp Kutusu sayıları).
   - Tüm modüllere hızlı erişim kartları, ilk 5 liderlik tablosu ve son eklenen 5 takım başvurusu.
   - Tüm sayfalarda ortak `_Layout.cshtml`, aktif menü vurgusu ve responsive Bootstrap 5 arayüz.

2. **Soft Delete (Geçici Silme) ve Çöp Kutusu (Restore)**
   - `Takim` ve `Oyuncu` varlıklarında `bool IsDeleted` (varsayılan `false`) ve `DateTime? DeletedAt` alanları.
   - Fiziksel silme (`Remove`) yerine geçici silme uygulanır; silinen kayıtlar listelerden gizlenir ve doğrudan Detay/Düzenleme URL'lerinden erişildiğinde `404 NotFound()` döndürülür.
   - **Çöp Kutusu (`/AnaSayfa/CopKutusu`)** sayfasından silinen kayıtlar görüntülenebilir ve **Geri Yükle (Restore)** ile tekrar aktif listeye alınabilir.

3. **Çoklu Kriterli Dinamik Filtreleme (`IQueryable`)**
   - `TakimListesi`, `OyuncuListesi` ve `Fikstur` sayfalarında `method="get"` ile çalışan, URL üzerinden paylaşılabilen ve seçili değerleri koruyan veritabanı düzeyinde (`IQueryable`) filtreleme.
   - Metin araması (`Contains`), ilişkili açılır listeler (Onay Durumu, Takım, Mevki, Maç Durumu), tarih ve sayısal aralık filtreleri, sıralama, sayfalama (Pagination) ve boş durum (Empty State) desteği.

4. **Admin Onayı Sonrası Belge Yükleme**
   - Yeni takım başvuruları varsayılan olarak **Beklemede** durumunda oluşturulur.
   - Yalnızca Admin tarafından **Onaylandı** statüsüne alınan takımlar belge yükleyebilir; arayüz kısıtlamasına ek olarak sunucu tarafında (`BelgeYukle`) veritabanından güncel onay durumu tekrar doğrulanır.
   - Sadece `.pdf`, `.docx`, `.xlsx`, `.jpg`, `.png` uzantıları ve maksimum **5 MB** dosya boyutu kabul edilir. Dosyalar `wwwroot/Uploads/Documents/` dizinine `Guid` tabanlı benzersiz isimle kaydedilir.

5. **Excel Dışa Aktarım (`.xlsx`) ve Dinamik PDF Raporlama**
   - **ClosedXML** ile aktif filtrelere uyumlu, biçimlendirilmiş (kalın/renkli başlık, AutoFit) `Kayit_Listesi_YYYYMMDD.xlsx` çıktısı.
   - **QuestPDF** ile aktif filtrelere uyumlu genel lig raporu ve tekil takım detay PDF raporu (üst bilgi, tablo yapısı ve `Sayfa X / Y` alt bilgisi).

---

## Kullanılan Teknolojiler

- **Framework:** ASP.NET Core MVC (.NET 10)
- **ORM & Veritabanı:** Entity Framework Core + SQL Server LocalDB (`(localdb)\mssqllocaldb`)
- **Kimlik Doğrulama:** Cookie Authentication & Rol Bazlı Yetkilendirme (`Admin`, `Editor`, `Kullanici`)
- **Excel Çıktısı:** ClosedXML
- **PDF Raporlama:** QuestPDF
- **Arayüz:** Bootstrap 5, Font Awesome 6

---

## Kurulum ve Yerel Ortamda Çalıştırma

1. Depoyu bilgisayarınıza klonlayın veya proje klasörünü Visual Studio ile açın (`vize_proje_ödevi_20_.slnx`).
2. `appsettings.json` dosyasındaki bağlantı dizesinin yerel SQL Server LocalDB örneğinizle uyumlu olduğunu kontrol edin:
   ```json
   "VarsayilanBaglanti": "Server=(localdb)\\mssqllocaldb;Database=HaliSahaLigDB;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
   ```
3. Projeyi çalıştırın:
   ```bash
   cd vize_proje_ödevi_20_
   dotnet run
   ```
   Uygulama ilk açılışta `VeriBaslatici` üzerinden veritabanını otomatik olarak oluşturur ve test için **14 takım, 22 oyuncu, 8 maç, roller ve kullanıcılar** (Seed Data) yükler.

### Varsayılan Giriş Bilgileri

| Rol | Kullanıcı Adı | Şifre |
|---|---|---|
| Admin | `admin` | `123` |
| Kullanıcı | `ahmet` | `123` |
| Editör | `mehmet` | `123` |

---

## GitHub'a Yükleme Komutları

Proje kök dizininde (`.gitignore` ve `README.md` dosyalarının bulunduğu klasörde):

```bash
git init
git add .
git commit -m "Soft delete, dashboard, dinamik filtreleme, belge yukleme, Excel ve PDF modulleri eklendi"
git branch -M main
git remote add origin <GITHUB_DEPO_ADRESI>
git push -u origin main
```
