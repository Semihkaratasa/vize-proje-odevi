using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Diagnostics;
using vize_proje_ödevi_20_.Models;
using vize_proje_ödevi_20_.Veri;

namespace vize_proje_ödevi_20_.Controllers
{
    public class AnaSayfaController : Controller
    {
        private readonly VeriTabaniBaglantisi _db;
        private readonly IWebHostEnvironment _env;

        public AnaSayfaController(VeriTabaniBaglantisi db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        // Ortak IQueryable Takım Filtreleme ve Sıralama Sorgusu (Veritabanı Düzeyinde)
        private IQueryable<Takim> TakimSorgusuOlustur(
            string? arama,
            int? durumFiltreId,
            DateTime? baslangicTarihi,
            DateTime? bitisTarihi,
            int? minPuan,
            int? maxPuan,
            string? sirala)
        {
            IQueryable<Takim> sorgu = _db.Takimlar
                .Include(t => t.Durum)
                .Include(t => t.Belgeler)
                .Where(t => !t.IsDeleted);

            if (!string.IsNullOrWhiteSpace(arama))
            {
                string aranan = arama.Trim();
                sorgu = sorgu.Where(t => t.Ad.Contains(aranan) || t.KaptanKullaniciAdi.Contains(aranan));
            }

            if (durumFiltreId.HasValue && durumFiltreId.Value > 0)
            {
                sorgu = sorgu.Where(t => t.DurumId == durumFiltreId.Value);
            }

            if (baslangicTarihi.HasValue)
            {
                sorgu = sorgu.Where(t => t.BasvuruTarihi >= baslangicTarihi.Value.Date);
            }

            if (bitisTarihi.HasValue)
            {
                var bitisSon = bitisTarihi.Value.Date.AddDays(1).AddTicks(-1);
                sorgu = sorgu.Where(t => t.BasvuruTarihi <= bitisSon);
            }

            if (minPuan.HasValue)
            {
                sorgu = sorgu.Where(t => t.Puan >= minPuan.Value);
            }

            if (maxPuan.HasValue)
            {
                sorgu = sorgu.Where(t => t.Puan <= maxPuan.Value);
            }

            sorgu = sirala switch
            {
                "puan_asc" => sorgu.OrderBy(t => t.Puan).ThenBy(t => t.Ad),
                "ad_asc" => sorgu.OrderBy(t => t.Ad),
                "ad_desc" => sorgu.OrderByDescending(t => t.Ad),
                "tarih_desc" => sorgu.OrderByDescending(t => t.BasvuruTarihi),
                "tarih_asc" => sorgu.OrderBy(t => t.BasvuruTarihi),
                _ => sorgu.OrderByDescending(t => t.Puan).ThenByDescending(t => t.Galibiyet).ThenBy(t => t.Ad)
            };

            return sorgu;
        }

        private static TakimListeViewModel TakimViewModelineDonustur(Takim t) => new TakimListeViewModel
        {
            Id = t.Id,
            Ad = t.Ad,
            KaptanKullaniciAdi = t.KaptanKullaniciAdi,
            BasvuruTarihi = t.BasvuruTarihi,
            DurumId = t.DurumId,
            DurumAdi = t.Durum?.DurumAdi ?? "Bilinmiyor",
            RozetRengi = t.Durum?.RozetRengi ?? "secondary",
            RedNedeni = t.RedNedeni,
            Aciklama = t.Aciklama,
            YuklenenBelgeSayisi = t.Belgeler?.Count ?? 0,
            Oynanan = t.Oynanan,
            Galibiyet = t.Galibiyet,
            Beraberlik = t.Beraberlik,
            Maglubiyet = t.Maglubiyet,
            Puan = t.Puan
        };

        // ============================================================
        // 1. KARŞILAMA EKRANI (ANA SAYFA / DASHBOARD)
        // ============================================================
        public async Task<IActionResult> Index()
        {
            var aktifTakimlar = _db.Takimlar.Include(t => t.Durum).Include(t => t.Belgeler).Where(t => !t.IsDeleted);

            var vm = new DashboardViewModel
            {
                ToplamTakimSayisi = await aktifTakimlar.CountAsync(),
                OnayliTakimSayisi = await aktifTakimlar.CountAsync(t => t.DurumId == 3),
                BekleyenTakimSayisi = await aktifTakimlar.CountAsync(t => t.DurumId == 1 || t.DurumId == 2),
                ReddedilenTakimSayisi = await aktifTakimlar.CountAsync(t => t.DurumId == 4),
                ToplamOyuncuSayisi = await _db.Oyuncular.CountAsync(o => !o.IsDeleted),
                ToplamMacSayisi = await _db.Maclar.CountAsync(),
                OynananMacSayisi = await _db.Maclar.CountAsync(m => m.OynandiMi),
                ToplamBelgeSayisi = await _db.Belgeler.CountAsync(),
                SilinenKayitSayisi = await _db.Takimlar.CountAsync(t => t.IsDeleted) + await _db.Oyuncular.CountAsync(o => o.IsDeleted),
                SonEklenenTakimlar = (await aktifTakimlar
                    .OrderByDescending(t => t.BasvuruTarihi)
                    .Take(5)
                    .ToListAsync())
                    .Select(TakimViewModelineDonustur)
                    .ToList(),
                LiderlikTablosu = (await aktifTakimlar
                    .Where(t => t.DurumId == 3)
                    .OrderByDescending(t => t.Puan)
                    .ThenByDescending(t => t.Galibiyet)
                    .Take(5)
                    .ToListAsync())
                    .Select(TakimViewModelineDonustur)
                    .ToList(),
                SonMaclar = await _db.Maclar
                    .OrderByDescending(m => m.OynandiMi)
                    .ThenByDescending(m => m.Id)
                    .Take(5)
                    .ToListAsync()
            };

            return View(vm);
        }

        // ============================================================
        // 2. TAKIM LİSTESİ, PUAN TABLOSU & ÇOKLU FİLTRELEME
        // ============================================================
        public async Task<IActionResult> TakimListesi(
            string? arama,
            int? durumFiltreId,
            DateTime? baslangicTarihi,
            DateTime? bitisTarihi,
            int? minPuan,
            int? maxPuan,
            string? sirala,
            int sayfa = 1)
        {
            const int sayfaBoyutu = 8;
            if (sayfa < 1) sayfa = 1;

            var sorgu = TakimSorgusuOlustur(arama, durumFiltreId, baslangicTarihi, bitisTarihi, minPuan, maxPuan, sirala);

            int toplamKayit = await sorgu.CountAsync();
            int toplamSayfa = Math.Max(1, (int)Math.Ceiling(toplamKayit / (double)sayfaBoyutu));
            if (sayfa > toplamSayfa) sayfa = toplamSayfa;

            var takimlar = await sorgu
                .Skip((sayfa - 1) * sayfaBoyutu)
                .Take(sayfaBoyutu)
                .ToListAsync();

            var liste = takimlar.Select(TakimViewModelineDonustur).ToList();

            ViewBag.Durumlar = await _db.Durumlar.ToListAsync();
            ViewBag.Arama = arama;
            ViewBag.SeciliDurumId = durumFiltreId;
            ViewBag.BaslangicTarihi = baslangicTarihi?.ToString("yyyy-MM-dd");
            ViewBag.BitisTarihi = bitisTarihi?.ToString("yyyy-MM-dd");
            ViewBag.MinPuan = minPuan;
            ViewBag.MaxPuan = maxPuan;
            ViewBag.Sirala = sirala;
            ViewBag.MevcutSayfa = sayfa;
            ViewBag.ToplamSayfa = toplamSayfa;
            ViewBag.ToplamKayit = toplamKayit;
            ViewBag.Belgeler = await _db.Belgeler.ToListAsync();

            return View(liste);
        }

        public async Task<IActionResult> TakimDetay(int id)
        {
            var takim = await _db.Takimlar
                .Include(t => t.Durum)
                .Include(t => t.Oyuncular.Where(o => !o.IsDeleted))
                .Include(t => t.Belgeler)
                .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);

            if (takim == null) return NotFound();

            return View(takim);
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> TakimDuzenle(int id)
        {
            var takim = await _db.Takimlar
                .Include(t => t.Durum)
                .Include(t => t.Belgeler)
                .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);
            if (takim == null) return NotFound();

            bool yetkiliMi = User.IsInRole("Admin") ||
                             string.Equals(takim.KaptanKullaniciAdi, User.Identity?.Name, StringComparison.OrdinalIgnoreCase);
            if (!yetkiliMi) return Forbid();

            ViewBag.Durumlar = await _db.Durumlar.ToListAsync();
            return View(takim);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TakimDuzenle(int id, string ad, string? kaptanKullaniciAdi, string? aciklama, IFormFile? basvuruDosyasi, bool tekrarOnayaGonder = false)
        {
            var takim = await _db.Takimlar.FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);
            if (takim == null) return NotFound();

            bool yetkiliMi = User.IsInRole("Admin") ||
                             string.Equals(takim.KaptanKullaniciAdi, User.Identity?.Name, StringComparison.OrdinalIgnoreCase);
            if (!yetkiliMi) return Forbid();

            if (string.IsNullOrWhiteSpace(ad))
            {
                TempData["Hata"] = "Takım adı boş olamaz.";
                return RedirectToAction("TakimDuzenle", new { id });
            }

            takim.Ad = ad.Trim();
            takim.Aciklama = string.IsNullOrWhiteSpace(aciklama) ? null : aciklama.Trim();

            if (User.IsInRole("Admin") && !string.IsNullOrWhiteSpace(kaptanKullaniciAdi))
                takim.KaptanKullaniciAdi = kaptanKullaniciAdi.Trim();

            // Reddedilen bir başvuru güncellenip tekrar onaya gönderilirse Beklemede durumuna çek
            if (tekrarOnayaGonder && takim.DurumId == 4)
            {
                takim.DurumId = 1;
                takim.RedNedeni = null;
            }

            if (basvuruDosyasi != null && basvuruDosyasi.Length > 0)
            {
                var (basarili, hataMesaji) = await DosyaKaydetAsync(takim.Id, basvuruDosyasi);
                if (!basarili)
                {
                    TempData["Hata"] = hataMesaji;
                    return RedirectToAction("TakimDuzenle", new { id });
                }
            }

            await _db.SaveChangesAsync();
            TempData["Mesaj"] = $"'{takim.Ad}' takım/başvuru bilgileri başarıyla güncellendi.";
            return RedirectToAction("TakimListesi");
        }

        private async Task<(bool Basarili, string? Hata)> DosyaKaydetAsync(int takimId, IFormFile dosya)
        {
            if (dosya.Length > 5 * 1024 * 1024)
                return (false, "Dosya boyutu en fazla 5 MB olabilir!");

            var izinliUzantilar = new[] { ".pdf", ".docx", ".xlsx", ".jpg", ".png", ".txt", ".zip" };
            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            if (!izinliUzantilar.Contains(uzanti))
                return (false, "Geçersiz dosya formatı! İzin verilen uzantılar: .pdf, .docx, .xlsx, .jpg, .png, .txt, .zip");

            string klasorYolu = Path.Combine(_env.WebRootPath, "Uploads", "Documents");
            if (!Directory.Exists(klasorYolu)) Directory.CreateDirectory(klasorYolu);

            string benzersizAd = $"{Guid.NewGuid()}{uzanti}";
            string tamYol = Path.Combine(klasorYolu, benzersizAd);

            using (var stream = new FileStream(tamYol, FileMode.Create))
            {
                await dosya.CopyToAsync(stream);
            }

            _db.Belgeler.Add(new YuklenenBelge
            {
                TakimId = takimId,
                OrijinalDosyaAdi = dosya.FileName,
                KayitliDosyaYolu = $"/Uploads/Documents/{benzersizAd}",
                YuklenmeTarihi = DateTime.Now,
                YukleyenKullanici = User.Identity?.Name ?? "Kullanici"
            });

            return (true, null);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TakimEkle(string takimAd, string? aciklama, IFormFile? basvuruDosyasi)
        {
            if (string.IsNullOrWhiteSpace(takimAd))
            {
                TempData["Hata"] = "Takım adı zorunludur.";
                return RedirectToAction("TakimListesi");
            }

            if (basvuruDosyasi != null && basvuruDosyasi.Length > 0)
            {
                if (basvuruDosyasi.Length > 5 * 1024 * 1024)
                {
                    TempData["Hata"] = "Başvuru dosyası en fazla 5 MB olabilir!";
                    return RedirectToAction("TakimListesi");
                }
                var izinli = new[] { ".pdf", ".docx", ".xlsx", ".jpg", ".png", ".txt", ".zip" };
                var uzanti = Path.GetExtension(basvuruDosyasi.FileName).ToLowerInvariant();
                if (!izinli.Contains(uzanti))
                {
                    TempData["Hata"] = "Geçersiz dosya uzantısı! İzin verilenler: .pdf, .docx, .xlsx, .jpg, .png, .txt, .zip";
                    return RedirectToAction("TakimListesi");
                }
            }

            var yeniTakim = new Takim
            {
                Ad = takimAd.Trim(),
                Aciklama = string.IsNullOrWhiteSpace(aciklama) ? null : aciklama.Trim(),
                KaptanKullaniciAdi = User.Identity?.Name ?? "Bilinmiyor",
                BasvuruTarihi = DateTime.Now,
                DurumId = 1, // Beklemede (Pending)
                IsDeleted = false
            };

            _db.Takimlar.Add(yeniTakim);
            await _db.SaveChangesAsync();

            if (basvuruDosyasi != null && basvuruDosyasi.Length > 0)
            {
                var (basarili, hata) = await DosyaKaydetAsync(yeniTakim.Id, basvuruDosyasi);
                if (basarili) await _db.SaveChangesAsync();
                else TempData["Hata"] = hata;
            }

            TempData["Mesaj"] = $"'{yeniTakim.Ad}' takım başvurunuz oluşturuldu. Başvurunuzu dilediğiniz zaman güncelleyebilirsiniz.";
            return RedirectToAction("TakimListesi");
        }

        // SOFT DELETE - Takım (Fiziksel Remove() YOK!)
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TakimSil(int id)
        {
            var takim = await _db.Takimlar.FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);
            if (takim == null) return NotFound();

            takim.IsDeleted = true;
            takim.DeletedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = $"'{takim.Ad}' takımı çöp kutusuna taşındı (Geçici Silme).";
            return RedirectToAction("TakimListesi");
        }

        // ============================================================
        // 3. BELGE YÜKLEME (ADMIN ONAYI SONRASI + SUNUCU DOĞRULAMA)
        // ============================================================
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BelgeYukle(int takimId, IFormFile dosya)
        {
            var takim = await _db.Takimlar.FirstOrDefaultAsync(t => t.Id == takimId && !t.IsDeleted);
            if (takim == null) return NotFound();

            // Sunucu taraflı güncel onay durumu kontrolü
            if (takim.DurumId != 3)
            {
                TempData["Hata"] = "Hata: Takımınız henüz Admin tarafından onaylanmadığı için belge yükleyemezsiniz!";
                return RedirectToAction("TakimListesi");
            }

            if (dosya == null || dosya.Length == 0)
            {
                TempData["Hata"] = "Lütfen yüklenecek bir dosya seçiniz.";
                return RedirectToAction("TakimListesi");
            }

            if (dosya.Length > 5 * 1024 * 1024)
            {
                TempData["Hata"] = "Dosya boyutu en fazla 5 MB olabilir!";
                return RedirectToAction("TakimListesi");
            }

            var izinliUzantilar = new[] { ".pdf", ".docx", ".xlsx", ".jpg", ".png" };
            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            if (!izinliUzantilar.Contains(uzanti))
            {
                TempData["Hata"] = "Geçersiz dosya formatı! Sadece .pdf, .docx, .xlsx, .jpg ve .png yüklenebilir.";
                return RedirectToAction("TakimListesi");
            }

            string klasorYolu = Path.Combine(_env.WebRootPath, "Uploads", "Documents");
            if (!Directory.Exists(klasorYolu)) Directory.CreateDirectory(klasorYolu);

            string benzersizAd = $"{Guid.NewGuid()}{uzanti}";
            string tamYol = Path.Combine(klasorYolu, benzersizAd);

            using (var stream = new FileStream(tamYol, FileMode.Create))
            {
                await dosya.CopyToAsync(stream);
            }

            _db.Belgeler.Add(new YuklenenBelge
            {
                TakimId = takimId,
                OrijinalDosyaAdi = dosya.FileName,
                KayitliDosyaYolu = $"/Uploads/Documents/{benzersizAd}",
                YuklenmeTarihi = DateTime.Now,
                YukleyenKullanici = User.Identity?.Name ?? "Kullanici"
            });
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = $"'{dosya.FileName}' belgesi başarıyla yüklendi.";
            return RedirectToAction("TakimListesi");
        }

        // ============================================================
        // 4. EXCEL DIŞA AKTARIM (FİLTRE UYUMLU - ClosedXML)
        // ============================================================
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ExcelIndir(
            string? arama,
            int? durumFiltreId,
            DateTime? baslangicTarihi,
            DateTime? bitisTarihi,
            int? minPuan,
            int? maxPuan,
            string? sirala)
        {
            var takimlar = await TakimSorgusuOlustur(arama, durumFiltreId, baslangicTarihi, bitisTarihi, minPuan, maxPuan, sirala).ToListAsync();
            var liste = takimlar.Select(TakimViewModelineDonustur).ToList();

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Takım ve Lig Listesi");

            string[] basliklar = { "Takım Adı", "Kaptan", "Başvuru Tarihi", "Onay Durumu", "Belge Sayısı", "Oynanan", "Galibiyet", "Beraberlik", "Mağlubiyet", "Puan" };
            for (int i = 0; i < basliklar.Length; i++)
            {
                worksheet.Cell(1, i + 1).Value = basliklar[i];
            }

            var baslikAraligi = worksheet.Range("A1:J1");
            baslikAraligi.Style.Font.Bold = true;
            baslikAraligi.Style.Fill.BackgroundColor = XLColor.DarkSlateBlue;
            baslikAraligi.Style.Font.FontColor = XLColor.White;
            baslikAraligi.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            int satir = 2;
            foreach (var item in liste)
            {
                worksheet.Cell(satir, 1).Value = item.Ad;
                worksheet.Cell(satir, 2).Value = item.KaptanKullaniciAdi;
                worksheet.Cell(satir, 3).Value = item.BasvuruTarihi.ToString("dd.MM.yyyy HH:mm");
                worksheet.Cell(satir, 4).Value = item.DurumAdi;
                worksheet.Cell(satir, 5).Value = item.YuklenenBelgeSayisi;
                worksheet.Cell(satir, 6).Value = item.Oynanan;
                worksheet.Cell(satir, 7).Value = item.Galibiyet;
                worksheet.Cell(satir, 8).Value = item.Beraberlik;
                worksheet.Cell(satir, 9).Value = item.Maglubiyet;
                worksheet.Cell(satir, 10).Value = item.Puan;

                if (satir % 2 == 1)
                {
                    worksheet.Range($"A{satir}:J{satir}").Style.Fill.BackgroundColor = XLColor.FromHtml("#F4F6F9");
                }
                satir++;
            }

            if (satir > 2)
            {
                worksheet.Range($"A1:J{satir - 1}").Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                worksheet.Range($"A1:J{satir - 1}").Style.Border.InsideBorder = XLBorderStyleValues.Hair;
            }

            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            string dosyaAdi = $"Kayit_Listesi_{DateTime.Now:yyyyMMdd}.xlsx";
            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", dosyaAdi);
        }

        // ============================================================
        // 5. DİNAMİK PDF RAPORU (FİLTRE UYUMLU + TEKİL TAKIM RAPORU)
        // ============================================================
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PdfRaporIndir(
            string? arama,
            int? durumFiltreId,
            DateTime? baslangicTarihi,
            DateTime? bitisTarihi,
            int? minPuan,
            int? maxPuan,
            string? sirala)
        {
            var takimlar = await TakimSorgusuOlustur(arama, durumFiltreId, baslangicTarihi, bitisTarihi, minPuan, maxPuan, sirala).ToListAsync();
            var liste = takimlar.Select(TakimViewModelineDonustur).ToList();

            var dokuman = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Header().Column(headerCol =>
                    {
                        headerCol.Item().Row(row =>
                        {
                            row.RelativeItem().Column(col =>
                            {
                                col.Item().Text("HALI SAHA LİG VE FİKSTÜR YÖNETİM SİSTEMİ").FontSize(15).SemiBold().FontColor(Colors.Blue.Darken3);
                                col.Item().Text("Resmi Takım Başvuru, Onay Durumu ve Puan Raporu").FontSize(10).FontColor(Colors.Grey.Darken1);
                            });
                            row.ConstantItem(160).AlignRight().Column(col =>
                            {
                                col.Item().Text($"Oluşturma: {DateTime.Now:dd.MM.yyyy HH:mm}").FontSize(9);
                                col.Item().Text($"Toplam Kayıt: {liste.Count}").FontSize(9).SemiBold();
                            });
                        });
                        headerCol.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Blue.Darken3);
                    });

                    page.Content().PaddingVertical(0.8f, Unit.Centimetre).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2.6f);
                            columns.RelativeColumn(1.8f);
                            columns.RelativeColumn(1.8f);
                            columns.RelativeColumn(1.8f);
                            columns.RelativeColumn(1.3f);
                            columns.RelativeColumn(1f);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Blue.Darken3).Padding(5).Text("Takım Adı").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Blue.Darken3).Padding(5).Text("Kaptan").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Blue.Darken3).Padding(5).Text("Başvuru Tarihi").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Blue.Darken3).Padding(5).Text("Onay Durumu").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Blue.Darken3).Padding(5).Text("Belge").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Blue.Darken3).Padding(5).Text("Puan").FontColor(Colors.White).Bold();
                        });

                        int index = 0;
                        foreach (var item in liste)
                        {
                            var bg = index % 2 == 1 ? Colors.Grey.Lighten4 : Colors.White;
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(item.Ad).SemiBold();
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(item.KaptanKullaniciAdi);
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(item.BasvuruTarihi.ToString("dd.MM.yyyy"));
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(item.DurumAdi);
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text($"{item.YuklenenBelgeSayisi} Adet");
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(item.Puan.ToString()).Bold();
                            index++;
                        }
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Sayfa ");
                        x.CurrentPageNumber();
                        x.Span(" / ");
                        x.TotalPages();
                    });
                });
            });

            byte[] pdfBytes = dokuman.GeneratePdf();
            return File(pdfBytes, "application/pdf", $"Lig_Raporu_{DateTime.Now:yyyyMMdd}.pdf");
        }

        [Authorize]
        public async Task<IActionResult> TakimPdfRapor(int id)
        {
            var takim = await _db.Takimlar
                .Include(t => t.Durum)
                .Include(t => t.Oyuncular.Where(o => !o.IsDeleted))
                .Include(t => t.Belgeler)
                .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);

            if (takim == null) return NotFound();

            var dokuman = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1.5f, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Header().Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text("HALI SAHA LİG YÖNETİM SİSTEMİ").FontSize(15).Bold().FontColor(Colors.Blue.Darken3);
                                c.Item().Text($"Takım Resmi Bilgi ve Kadro Belgesi: {takim.Ad}").FontSize(11).FontColor(Colors.Grey.Darken2);
                            });
                            row.ConstantItem(140).AlignRight().Text($"Tarih: {DateTime.Now:dd.MM.yyyy HH:mm}").FontSize(9);
                        });
                        col.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Blue.Darken3);
                    });

                    page.Content().PaddingVertical(0.8f, Unit.Centimetre).Column(col =>
                    {
                        col.Spacing(10);
                        col.Item().Background(Colors.Grey.Lighten4).Padding(10).Column(info =>
                        {
                            info.Item().Text($"Takım Adı: {takim.Ad}").Bold().FontSize(12);
                            info.Item().Text($"Kaptan: {takim.KaptanKullaniciAdi}");
                            info.Item().Text($"Başvuru Tarihi: {takim.BasvuruTarihi:dd.MM.yyyy HH:mm}");
                            info.Item().Text($"Admin Onay Durumu: {takim.Durum?.DurumAdi ?? "Bilinmiyor"}");
                            info.Item().Text($"Lig İstatistikleri: {takim.Oynanan} Maç | {takim.Galibiyet}G - {takim.Beraberlik}B - {takim.Maglubiyet}M | {takim.Puan} Puan");
                            info.Item().Text($"Yüklenen Belge Sayısı: {takim.Belgeler.Count} Adet");
                        });

                        col.Item().Text("Aktif Oyuncu Kadrosu").Bold().FontSize(12).FontColor(Colors.Blue.Darken2);
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn(3);
                                c.RelativeColumn(2);
                                c.RelativeColumn(1);
                                c.RelativeColumn(1);
                                c.RelativeColumn(1);
                            });
                            table.Header(h =>
                            {
                                h.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Ad Soyad").Bold();
                                h.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Mevki").Bold();
                                h.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("No").Bold();
                                h.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Gol").Bold();
                                h.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Asist").Bold();
                            });
                            foreach (var o in takim.Oyuncular)
                            {
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(o.Ad);
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(o.Mevki);
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(o.Formano.ToString());
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(o.Gol.ToString());
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(o.Asist.ToString());
                            }
                        });
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Sayfa ");
                        x.CurrentPageNumber();
                        x.Span(" / ");
                        x.TotalPages();
                    });
                });
            });

            return File(dokuman.GeneratePdf(), "application/pdf", $"Takim_Raporu_{takim.Id}_{DateTime.Now:yyyyMMdd}.pdf");
        }

        // KULLANICILAR İÇİN MEVCUT PUAN DURUMU PDF RAPORU (HERKES İNDİREBİLİR)
        public async Task<IActionResult> PuanDurumuPdfIndir()
        {
            var takimlar = await _db.Takimlar
                .Include(t => t.Durum)
                .Where(t => !t.IsDeleted)
                .OrderByDescending(t => t.Puan)
                .ThenByDescending(t => t.Galibiyet)
                .ThenBy(t => t.Ad)
                .ToListAsync();

            var dokuman = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Header().Column(headerCol =>
                    {
                        headerCol.Item().Row(row =>
                        {
                            row.RelativeItem().Column(col =>
                            {
                                col.Item().Text("HALI SAHA LİGİ - GÜNCEL PUAN DURUMU").FontSize(15).SemiBold().FontColor(Colors.Green.Darken3);
                                col.Item().Text("Aktif Takımlar Lig Sıralaması ve Maç İstatistikleri").FontSize(10).FontColor(Colors.Grey.Darken1);
                            });
                            row.ConstantItem(160).AlignRight().Column(col =>
                            {
                                col.Item().Text($"Tarih: {DateTime.Now:dd.MM.yyyy HH:mm}").FontSize(9);
                                col.Item().Text($"Toplam Takım: {takimlar.Count}").FontSize(9).SemiBold();
                            });
                        });
                        headerCol.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Green.Darken3);
                    });

                    page.Content().PaddingVertical(0.8f, Unit.Centimetre).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(32);
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(1.8f);
                            columns.ConstantColumn(32);
                            columns.ConstantColumn(32);
                            columns.ConstantColumn(32);
                            columns.ConstantColumn(32);
                            columns.ConstantColumn(42);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Green.Darken3).Padding(5).Text("#").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Green.Darken3).Padding(5).Text("Takım Adı").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Green.Darken3).Padding(5).Text("Durum").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Green.Darken3).Padding(5).AlignCenter().Text("O").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Green.Darken3).Padding(5).AlignCenter().Text("G").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Green.Darken3).Padding(5).AlignCenter().Text("B").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Green.Darken3).Padding(5).AlignCenter().Text("M").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Green.Darken3).Padding(5).AlignCenter().Text("Puan").FontColor(Colors.White).Bold();
                        });

                        int sira = 1;
                        foreach (var t in takimlar)
                        {
                            var bg = sira % 2 == 0 ? Colors.Grey.Lighten4 : Colors.White;
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(sira.ToString()).Bold();
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(t.Ad).SemiBold();
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(t.Durum?.DurumAdi ?? "-");
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignCenter().Text(t.Oynanan.ToString());
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignCenter().Text(t.Galibiyet.ToString());
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignCenter().Text(t.Beraberlik.ToString());
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignCenter().Text(t.Maglubiyet.ToString());
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignCenter().Text(t.Puan.ToString()).Bold().FontColor(Colors.Green.Darken3);
                            sira++;
                        }
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Sayfa ");
                        x.CurrentPageNumber();
                        x.Span(" / ");
                        x.TotalPages();
                    });
                });
            });

            return File(dokuman.GeneratePdf(), "application/pdf", $"Puan_Durumu_{DateTime.Now:yyyyMMdd}.pdf");
        }

        // KULLANICILAR İÇİN OYUNCU İSİMLERİ VE KADRO PDF RAPORU (HERKES İNDİREBİLİR)
        public async Task<IActionResult> OyuncularPdfIndir(string? arama, int? takimId, string? mevki, int? minGol, int? maxGol, string? sirala)
        {
            IQueryable<Oyuncu> sorgu = _db.Oyuncular
                .Include(o => o.Takim)
                .Where(o => !o.IsDeleted);

            if (!string.IsNullOrWhiteSpace(arama))
            {
                string aranan = arama.Trim();
                sorgu = sorgu.Where(o => o.Ad.Contains(aranan) || (o.Takim != null && o.Takim.Ad.Contains(aranan)));
            }
            if (takimId.HasValue && takimId.Value > 0) sorgu = sorgu.Where(o => o.TakimId == takimId.Value);
            if (!string.IsNullOrWhiteSpace(mevki)) sorgu = sorgu.Where(o => o.Mevki == mevki);
            if (minGol.HasValue) sorgu = sorgu.Where(o => o.Gol >= minGol.Value);
            if (maxGol.HasValue) sorgu = sorgu.Where(o => o.Gol <= maxGol.Value);

            sorgu = sirala switch
            {
                "gol_desc" => sorgu.OrderByDescending(o => o.Gol).ThenBy(o => o.Ad),
                "asist_desc" => sorgu.OrderByDescending(o => o.Asist).ThenBy(o => o.Ad),
                "ad_desc" => sorgu.OrderByDescending(o => o.Ad),
                _ => sorgu.OrderBy(o => o.Takim != null ? o.Takim.Ad : "ZZZ").ThenBy(o => o.Ad)
            };

            var oyuncular = await sorgu.ToListAsync();

            var dokuman = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Header().Column(headerCol =>
                    {
                        headerCol.Item().Row(row =>
                        {
                            row.RelativeItem().Column(col =>
                            {
                                col.Item().Text("HALI SAHA LİGİ - OYUNCU İSİM LİSTESİ VE KADROLAR").FontSize(14).SemiBold().FontColor(Colors.Blue.Darken3);
                                col.Item().Text("Aktif Oyuncular, Takımları ve Sezon İstatistikleri").FontSize(10).FontColor(Colors.Grey.Darken1);
                            });
                            row.ConstantItem(160).AlignRight().Column(col =>
                            {
                                col.Item().Text($"Tarih: {DateTime.Now:dd.MM.yyyy HH:mm}").FontSize(9);
                                col.Item().Text($"Toplam Oyuncu: {oyuncular.Count}").FontSize(9).SemiBold();
                            });
                        });
                        headerCol.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Blue.Darken3);
                    });

                    page.Content().PaddingVertical(0.8f, Unit.Centimetre).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(36);
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(1.8f);
                            columns.RelativeColumn(2.4f);
                            columns.ConstantColumn(38);
                            columns.ConstantColumn(38);
                            columns.ConstantColumn(40);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Blue.Darken3).Padding(5).AlignCenter().Text("No").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Blue.Darken3).Padding(5).Text("Oyuncu Adı Soyadı").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Blue.Darken3).Padding(5).Text("Mevki").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Blue.Darken3).Padding(5).Text("Takımı").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Blue.Darken3).Padding(5).AlignCenter().Text("Maç").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Blue.Darken3).Padding(5).AlignCenter().Text("Gol").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Blue.Darken3).Padding(5).AlignCenter().Text("Asist").FontColor(Colors.White).Bold();
                        });

                        int idx = 0;
                        foreach (var o in oyuncular)
                        {
                            var bg = idx % 2 == 1 ? Colors.Grey.Lighten4 : Colors.White;
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignCenter().Text($"#{o.Formano}");
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(o.Ad).SemiBold();
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(o.Mevki);
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(o.Takim?.Ad ?? "Takımsız");
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignCenter().Text(o.MacSayisi.ToString());
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignCenter().Text(o.Gol.ToString()).Bold();
                            table.Cell().Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignCenter().Text(o.Asist.ToString());
                            idx++;
                        }
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Sayfa ");
                        x.CurrentPageNumber();
                        x.Span(" / ");
                        x.TotalPages();
                    });
                });
            });

            return File(dokuman.GeneratePdf(), "application/pdf", $"Oyuncu_Listesi_{DateTime.Now:yyyyMMdd}.pdf");
        }

        // ============================================================
        // 6. SİLİNEN KAYITLAR / ÇÖP KUTUSU VE GERİ YÜKLEME (RESTORE)
        // ============================================================
        [Authorize]
        public async Task<IActionResult> CopKutusu()
        {
            var vm = new CopKutusuViewModel
            {
                SilinenTakimlar = await _db.Takimlar
                    .Include(t => t.Durum)
                    .Where(t => t.IsDeleted)
                    .OrderByDescending(t => t.DeletedAt)
                    .ToListAsync(),
                SilinenOyuncular = await _db.Oyuncular
                    .Include(o => o.Takim)
                    .Where(o => o.IsDeleted)
                    .OrderByDescending(o => o.DeletedAt)
                    .ToListAsync()
            };

            return View(vm);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TakimGeriYukle(int id)
        {
            var takim = await _db.Takimlar.FirstOrDefaultAsync(t => t.Id == id && t.IsDeleted);
            if (takim == null) return NotFound();

            takim.IsDeleted = false;
            takim.DeletedAt = null;
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = $"'{takim.Ad}' takımı başarıyla geri yüklendi ve aktif listeye döndü.";
            return RedirectToAction("CopKutusu");
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OyuncuGeriYukle(int id)
        {
            var oyuncu = await _db.Oyuncular.FirstOrDefaultAsync(o => o.Id == id && o.IsDeleted);
            if (oyuncu == null) return NotFound();

            oyuncu.IsDeleted = false;
            oyuncu.DeletedAt = null;
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = $"'{oyuncu.Ad}' oyuncusu başarıyla geri yüklendi ve kadro listesine döndü.";
            return RedirectToAction("CopKutusu");
        }

        // ============================================================
        // 7. OYUNCU LİSTESİ (IQueryable FİLTRELEME + SOFT DELETE)
        // ============================================================
        public async Task<IActionResult> OyuncuListesi(
            string? arama,
            int? takimId,
            string? mevki,
            int? minGol,
            int? maxGol,
            string? sirala,
            int sayfa = 1)
        {
            const int sayfaBoyutu = 10;
            if (sayfa < 1) sayfa = 1;

            IQueryable<Oyuncu> sorgu = _db.Oyuncular
                .Include(o => o.Takim)
                .Where(o => !o.IsDeleted);

            if (!string.IsNullOrWhiteSpace(arama))
            {
                string aranan = arama.Trim();
                sorgu = sorgu.Where(o => o.Ad.Contains(aranan) || (o.Takim != null && o.Takim.Ad.Contains(aranan)));
            }

            if (takimId.HasValue && takimId.Value > 0)
            {
                sorgu = sorgu.Where(o => o.TakimId == takimId.Value);
            }

            if (!string.IsNullOrWhiteSpace(mevki))
            {
                sorgu = sorgu.Where(o => o.Mevki == mevki);
            }

            if (minGol.HasValue)
            {
                sorgu = sorgu.Where(o => o.Gol >= minGol.Value);
            }

            if (maxGol.HasValue)
            {
                sorgu = sorgu.Where(o => o.Gol <= maxGol.Value);
            }

            sorgu = sirala switch
            {
                "gol_desc" => sorgu.OrderByDescending(o => o.Gol).ThenBy(o => o.Ad),
                "asist_desc" => sorgu.OrderByDescending(o => o.Asist).ThenBy(o => o.Ad),
                "ad_desc" => sorgu.OrderByDescending(o => o.Ad),
                _ => sorgu.OrderBy(o => o.Ad)
            };

            int toplamKayit = await sorgu.CountAsync();
            int toplamSayfa = Math.Max(1, (int)Math.Ceiling(toplamKayit / (double)sayfaBoyutu));
            if (sayfa > toplamSayfa) sayfa = toplamSayfa;

            var oyuncular = await sorgu
                .Skip((sayfa - 1) * sayfaBoyutu)
                .Take(sayfaBoyutu)
                .ToListAsync();

            ViewBag.Takimlar = await _db.Takimlar.Where(t => !t.IsDeleted).OrderBy(t => t.Ad).ToListAsync();
            ViewBag.Mevkiler = new List<string> { "Kaleci", "Defans", "Orta Saha", "Forvet" };
            ViewBag.Arama = arama;
            ViewBag.SeciliTakimId = takimId;
            ViewBag.SeciliMevki = mevki;
            ViewBag.MinGol = minGol;
            ViewBag.MaxGol = maxGol;
            ViewBag.Sirala = sirala;
            ViewBag.MevcutSayfa = sayfa;
            ViewBag.ToplamSayfa = toplamSayfa;
            ViewBag.ToplamKayit = toplamKayit;

            return View(oyuncular);
        }

        public async Task<IActionResult> OyuncuDetay(int id)
        {
            var oyuncu = await _db.Oyuncular
                .Include(o => o.Takim)
                .FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted);

            if (oyuncu == null) return NotFound();

            return View(oyuncu);
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> OyuncuDuzenle(int id)
        {
            var oyuncu = await _db.Oyuncular.FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted);
            if (oyuncu == null) return NotFound();

            ViewBag.Takimlar = await _db.Takimlar.Where(t => !t.IsDeleted).OrderBy(t => t.Ad).ToListAsync();
            return View(oyuncu);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OyuncuEkle(Oyuncu yeniOyuncu)
        {
            if (string.IsNullOrWhiteSpace(yeniOyuncu.Ad))
            {
                TempData["Hata"] = "Oyuncu adı boş olamaz.";
                return RedirectToAction("OyuncuListesi");
            }

            yeniOyuncu.IsDeleted = false;
            _db.Oyuncular.Add(yeniOyuncu);
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = $"'{yeniOyuncu.Ad}' oyuncusu kadroya eklendi.";
            return RedirectToAction("OyuncuListesi");
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OyuncuGuncelle(Oyuncu guncelOyuncu)
        {
            var mevcut = await _db.Oyuncular.FirstOrDefaultAsync(o => o.Id == guncelOyuncu.Id && !o.IsDeleted);
            if (mevcut == null) return NotFound();

            mevcut.Ad = guncelOyuncu.Ad;
            mevcut.Mevki = guncelOyuncu.Mevki;
            mevcut.TakimId = guncelOyuncu.TakimId;
            mevcut.Formano = guncelOyuncu.Formano;
            mevcut.Gol = guncelOyuncu.Gol;
            mevcut.Asist = guncelOyuncu.Asist;
            mevcut.MacSayisi = guncelOyuncu.MacSayisi;

            await _db.SaveChangesAsync();
            TempData["Mesaj"] = $"'{mevcut.Ad}' oyuncu bilgileri güncellendi.";
            return RedirectToAction("OyuncuListesi");
        }

        // SOFT DELETE - Oyuncu (Fiziksel Remove() YOK!)
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OyuncuSil(int id)
        {
            var oyuncu = await _db.Oyuncular.FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted);
            if (oyuncu == null) return NotFound();

            oyuncu.IsDeleted = true;
            oyuncu.DeletedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = $"'{oyuncu.Ad}' oyuncusu çöp kutusuna taşındı (Geçici Silme).";
            return RedirectToAction("OyuncuListesi");
        }

        // ============================================================
        // 8. FİKSTÜR VE MAÇLAR (IQueryable FİLTRELEME)
        // ============================================================
        public async Task<IActionResult> Fikstur(string? arama, string? durum)
        {
            IQueryable<Mac> sorgu = _db.Maclar;

            if (!string.IsNullOrWhiteSpace(arama))
            {
                string aranan = arama.Trim();
                sorgu = sorgu.Where(m => m.EvSahibiTakimAdi.Contains(aranan) || m.DeplasmanTakimAdi.Contains(aranan));
            }

            if (durum == "oynandi")
            {
                sorgu = sorgu.Where(m => m.OynandiMi);
            }
            else if (durum == "oynanmadi")
            {
                sorgu = sorgu.Where(m => !m.OynandiMi);
            }

            var maclar = await sorgu.OrderBy(m => m.OynandiMi).ThenBy(m => m.Id).ToListAsync();

            ViewBag.Arama = arama;
            ViewBag.Durum = durum;
            ViewBag.ToplamKayit = maclar.Count;

            return View(maclar);
        }

        // ============================================================
        // 9. ADMIN & MODERATÖR (EDİTÖR) PANELİ & ROL YÖNETİMİ
        // ============================================================
        [Authorize(Roles = "Admin,Editor")]
        public async Task<IActionResult> AdminPaneli(int? durumFiltreId)
        {
            var sorgu = TakimSorgusuOlustur(null, durumFiltreId, null, null, null, null, "tarih_desc");
            var takimlar = (await sorgu.ToListAsync()).Select(TakimViewModelineDonustur).ToList();

            ViewBag.Takimlar = takimlar;
            ViewBag.Durumlar = await _db.Durumlar.ToListAsync();
            ViewBag.SeciliDurumId = durumFiltreId;

            if (User.IsInRole("Admin"))
            {
                ViewBag.Maclar = await _db.Maclar.OrderBy(m => m.OynandiMi).ThenByDescending(m => m.Id).ToListAsync();
                ViewBag.OnayliTakimlar = await _db.Takimlar.Where(t => !t.IsDeleted && t.DurumId == 3).OrderBy(t => t.Ad).ToListAsync();
                ViewBag.KullaniciSayisi = await _db.Kullanicilar.CountAsync();
                ViewBag.SilinenSayisi = await _db.Takimlar.CountAsync(t => t.IsDeleted) + await _db.Oyuncular.CountAsync(o => o.IsDeleted);
            }

            ViewBag.BekleyenSayisi = await _db.Takimlar.CountAsync(t => !t.IsDeleted && (t.DurumId == 1 || t.DurumId == 2));
            ViewBag.OnayliSayisi = await _db.Takimlar.CountAsync(t => !t.IsDeleted && t.DurumId == 3);
            ViewBag.ReddedilenSayisi = await _db.Takimlar.CountAsync(t => !t.IsDeleted && t.DurumId == 4);

            return View();
        }

        [Authorize(Roles = "Admin,Editor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TakimDurumGuncelle(int takimId, int yeniDurumId, string? redNedeni)
        {
            var islemYapan = await _db.Kullanicilar.FirstOrDefaultAsync(k => k.KullaniciAdi == User.Identity!.Name);
            if (islemYapan == null || (islemYapan.RolAdi != "Admin" && islemYapan.RolAdi != "Editor"))
                return Forbid();

            var takim = await _db.Takimlar.FirstOrDefaultAsync(t => t.Id == takimId && !t.IsDeleted);
            if (takim == null) return NotFound();

            // Reddedildi (Id = 4) seçildiyse red nedeni açıklaması ZORUNLU!
            if (yeniDurumId == 4 && string.IsNullOrWhiteSpace(redNedeni))
            {
                TempData["Hata"] = $"'{takim.Ad}' başvurusu reddedilirken red nedeni açıklamasını doldurmak zorunludur!";
                return RedirectToAction("AdminPaneli");
            }

            takim.DurumId = yeniDurumId;
            takim.RedNedeni = yeniDurumId == 4 ? redNedeni!.Trim() : null;

            await _db.SaveChangesAsync();
            TempData["Mesaj"] = yeniDurumId == 4
                ? $"'{takim.Ad}' takımı reddedildi. Neden: {takim.RedNedeni}"
                : $"'{takim.Ad}' takımının onay durumu güncellendi.";
            return RedirectToAction("AdminPaneli");
        }

        // ADMIN ÖZEL: Manuel Yeni Karşılaşma Oluşturma
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MacEkle(int evSahibiTakimId, int deplasmanTakimId, int? evSkor, int? depSkor)
        {
            if (evSahibiTakimId == deplasmanTakimId)
            {
                TempData["Hata"] = "Ev sahibi ve deplasman takımı aynı olamaz!";
                return RedirectToAction("AdminPaneli");
            }

            var evTakim = await _db.Takimlar.FirstOrDefaultAsync(t => t.Id == evSahibiTakimId && !t.IsDeleted);
            var depTakim = await _db.Takimlar.FirstOrDefaultAsync(t => t.Id == deplasmanTakimId && !t.IsDeleted);

            if (evTakim == null || depTakim == null)
            {
                TempData["Hata"] = "Seçilen takımlar bulunamadı.";
                return RedirectToAction("AdminPaneli");
            }

            bool oynandiMi = evSkor.HasValue && depSkor.HasValue;

            _db.Maclar.Add(new Mac
            {
                EvSahibiTakimId = evTakim.Id,
                EvSahibiTakimAdi = evTakim.Ad,
                DeplasmanTakimId = depTakim.Id,
                DeplasmanTakimAdi = depTakim.Ad,
                EvSahibiSkor = oynandiMi ? evSkor : null,
                DeplasmanSkor = oynandiMi ? depSkor : null,
                OynandiMi = oynandiMi
            });

            await _db.SaveChangesAsync();
            if (oynandiMi) VeriBaslatici.PuanTablosunuGuncelle(_db);

            TempData["Mesaj"] = $"{evTakim.Ad} vs {depTakim.Ad} karşılaşması başarıyla oluşturuldu.";
            return RedirectToAction("AdminPaneli");
        }

        // ADMIN ÖZEL: Karşılaşma Silme
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MacSil(int macId)
        {
            var mac = await _db.Maclar.FirstOrDefaultAsync(m => m.Id == macId);
            if (mac != null)
            {
                _db.Maclar.Remove(mac);
                await _db.SaveChangesAsync();
                VeriBaslatici.PuanTablosunuGuncelle(_db);
                TempData["Mesaj"] = $"{mac.EvSahibiTakimAdi} - {mac.DeplasmanTakimAdi} karşılaşması silindi ve puan tablosu güncellendi.";
            }
            return RedirectToAction("AdminPaneli");
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> KullaniciRolYonetimi()
        {
            // Sunucu taraflı veritabanı rol doğrulaması
            var aktifKullanici = await _db.Kullanicilar.FirstOrDefaultAsync(k => k.KullaniciAdi == User.Identity!.Name);
            if (aktifKullanici == null || aktifKullanici.RolAdi != "Admin")
                return Forbid();

            ViewBag.Roller = await _db.Roller.ToListAsync();
            return View(await _db.Kullanicilar.OrderBy(k => k.Id).ToListAsync());
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KullaniciRolGuncelle(int kullaniciId, int yeniRolId)
        {
            // Sadece veritabanında gerçekten Admin yetkisine sahip kullanıcı rol değiştirebilir
            var islemYapan = await _db.Kullanicilar.FirstOrDefaultAsync(k => k.KullaniciAdi == User.Identity!.Name);
            if (islemYapan == null || islemYapan.RolAdi != "Admin")
            {
                return Forbid();
            }

            var hedefKullanici = await _db.Kullanicilar.FirstOrDefaultAsync(k => k.Id == kullaniciId);
            var yeniRol = await _db.Roller.FirstOrDefaultAsync(r => r.Id == yeniRolId);

            if (hedefKullanici != null && yeniRol != null)
            {
                // Ana sistem yöneticisi (admin) hesabı korumalıdır
                if (string.Equals(hedefKullanici.KullaniciAdi, "admin", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["Hata"] = "Güvenlik Uyarısı: Ana sistem yöneticisi (admin) rolü değiştirilemez!";
                    return RedirectToAction("KullaniciRolYonetimi");
                }

                // Kullanıcı kendi rolünü değiştiremez
                if (string.Equals(hedefKullanici.KullaniciAdi, islemYapan.KullaniciAdi, StringComparison.OrdinalIgnoreCase))
                {
                    TempData["Hata"] = "Güvenlik Uyarısı: Kendi rolünüzü değiştiremezsiniz!";
                    return RedirectToAction("KullaniciRolYonetimi");
                }

                // Ana admin dışındaki yöneticiler başka bir Admin kullanıcının rolünü değiştiremez
                if (hedefKullanici.RolAdi == "Admin" && !string.Equals(islemYapan.KullaniciAdi, "admin", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["Hata"] = "Güvenlik Uyarısı: Başka bir Admin kullanıcının rolünü yalnızca ana sistem yöneticisi değiştirebilir!";
                    return RedirectToAction("KullaniciRolYonetimi");
                }

                hedefKullanici.RolId = yeniRol.Id;
                hedefKullanici.RolAdi = yeniRol.RolAdi;
                await _db.SaveChangesAsync();
                TempData["Mesaj"] = $"{hedefKullanici.AdSoyad} kullanıcısının rolü '{yeniRol.RolAdi}' olarak güncellendi.";
            }
            return RedirectToAction("KullaniciRolYonetimi");
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FiksturOlustur()
        {
            var onayliTakimlar = await _db.Takimlar
                .Where(t => !t.IsDeleted && t.DurumId == 3)
                .ToListAsync();

            _db.Maclar.RemoveRange(_db.Maclar);
            await _db.SaveChangesAsync();

            for (int i = 0; i < onayliTakimlar.Count; i++)
            {
                for (int j = i + 1; j < onayliTakimlar.Count; j++)
                {
                    _db.Maclar.Add(new Mac
                    {
                        EvSahibiTakimId = onayliTakimlar[i].Id,
                        EvSahibiTakimAdi = onayliTakimlar[i].Ad,
                        DeplasmanTakimId = onayliTakimlar[j].Id,
                        DeplasmanTakimAdi = onayliTakimlar[j].Ad,
                        OynandiMi = false
                    });
                }
            }

            await _db.SaveChangesAsync();
            VeriBaslatici.PuanTablosunuGuncelle(_db);
            TempData["Mesaj"] = $"{onayliTakimlar.Count} onaylı takım için yeni fikstür oluşturuldu.";
            return RedirectToAction("AdminPaneli");
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MacSkorGuncelle(int macId, int evSkor, int depSkor)
        {
            var mac = await _db.Maclar.FirstOrDefaultAsync(m => m.Id == macId);
            if (mac != null)
            {
                mac.EvSahibiSkor = evSkor;
                mac.DeplasmanSkor = depSkor;
                mac.OynandiMi = true;
                await _db.SaveChangesAsync();
                VeriBaslatici.PuanTablosunuGuncelle(_db);
                TempData["Mesaj"] = $"{mac.EvSahibiTakimAdi} {evSkor} - {depSkor} {mac.DeplasmanTakimAdi} skoru kaydedildi.";
            }
            return RedirectToAction("AdminPaneli");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Hata()
        {
            return View("Error", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
