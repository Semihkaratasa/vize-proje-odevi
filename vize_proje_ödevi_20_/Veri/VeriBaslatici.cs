using Microsoft.EntityFrameworkCore;
using vize_proje_ödevi_20_.Araclar;
using vize_proje_ödevi_20_.Models;

namespace vize_proje_ödevi_20_.Veri
{
    public static class VeriBaslatici
    {
        public static void Baslat(VeriTabaniBaglantisi db)
        {
            db.Database.EnsureCreated();

            // Mevcut veritabanında yeni sütunlar yoksa otomatik ekle (RedNedeni, Aciklama)
            db.Database.ExecuteSqlRaw(@"
                IF COL_LENGTH('Takimlar', 'RedNedeni') IS NULL
                    ALTER TABLE [Takimlar] ADD [RedNedeni] nvarchar(500) NULL;
                IF COL_LENGTH('Takimlar', 'Aciklama') IS NULL
                    ALTER TABLE [Takimlar] ADD [Aciklama] nvarchar(500) NULL;
            ");

            if (!db.Roller.Any())
            {
                db.Roller.AddRange(
                    new Rol { RolAdi = "Admin" },
                    new Rol { RolAdi = "Kullanici" },
                    new Rol { RolAdi = "Editor" }
                );
                db.SaveChanges();
            }

            if (!db.Durumlar.Any())
            {
                db.Durumlar.AddRange(
                    new DurumReferans { DurumAdi = "Beklemede", RozetRengi = "warning" },
                    new DurumReferans { DurumAdi = "İnceleniyor", RozetRengi = "info" },
                    new DurumReferans { DurumAdi = "Onaylandı", RozetRengi = "success" },
                    new DurumReferans { DurumAdi = "Reddedildi", RozetRengi = "danger" }
                );
                db.SaveChanges();
            }

            var adminRol = db.Roller.First(r => r.RolAdi == "Admin");
            var kullaniciRol = db.Roller.First(r => r.RolAdi == "Kullanici");
            var editorRol = db.Roller.First(r => r.RolAdi == "Editor");

            if (!db.Kullanicilar.Any())
            {
                db.Kullanicilar.AddRange(
                    new Kullanici { AdSoyad = "Sistem Yöneticisi", KullaniciAdi = "admin", SifreHash = SifreYardimcisi.HashOlustur("123"), RolId = adminRol.Id, RolAdi = adminRol.RolAdi },
                    new Kullanici { AdSoyad = "Ahmet Demir", KullaniciAdi = "ahmet", SifreHash = SifreYardimcisi.HashOlustur("123"), RolId = kullaniciRol.Id, RolAdi = kullaniciRol.RolAdi },
                    new Kullanici { AdSoyad = "Mehmet Kaya", KullaniciAdi = "mehmet", SifreHash = SifreYardimcisi.HashOlustur("123"), RolId = editorRol.Id, RolAdi = editorRol.RolAdi },
                    new Kullanici { AdSoyad = "Caner Yıldız", KullaniciAdi = "caner", SifreHash = SifreYardimcisi.HashOlustur("123"), RolId = kullaniciRol.Id, RolAdi = kullaniciRol.RolAdi }
                );
                db.SaveChanges();
            }

            if (!db.Takimlar.Any())
            {
                int beklemede = db.Durumlar.First(d => d.DurumAdi == "Beklemede").Id;
                int inceleniyor = db.Durumlar.First(d => d.DurumAdi == "İnceleniyor").Id;
                int onaylandi = db.Durumlar.First(d => d.DurumAdi == "Onaylandı").Id;
                int reddedildi = db.Durumlar.First(d => d.DurumAdi == "Reddedildi").Id;

                var takimlar = new List<Takim>
                {
                    new Takim { Ad = "Galatasaray", KaptanKullaniciAdi = "admin", BasvuruTarihi = DateTime.Now.AddDays(-20), DurumId = onaylandi },
                    new Takim { Ad = "Fenerbahçe", KaptanKullaniciAdi = "admin", BasvuruTarihi = DateTime.Now.AddDays(-18), DurumId = onaylandi },
                    new Takim { Ad = "Beşiktaş", KaptanKullaniciAdi = "admin", BasvuruTarihi = DateTime.Now.AddDays(-16), DurumId = onaylandi },
                    new Takim { Ad = "Trabzonspor", KaptanKullaniciAdi = "mehmet", BasvuruTarihi = DateTime.Now.AddDays(-15), DurumId = onaylandi },
                    new Takim { Ad = "Başakşehir FK", KaptanKullaniciAdi = "mehmet", BasvuruTarihi = DateTime.Now.AddDays(-14), DurumId = onaylandi },
                    new Takim { Ad = "Samsunspor", KaptanKullaniciAdi = "ahmet", BasvuruTarihi = DateTime.Now.AddDays(-12), DurumId = onaylandi },
                    new Takim { Ad = "Göztepe", KaptanKullaniciAdi = "ahmet", BasvuruTarihi = DateTime.Now.AddDays(-10), DurumId = beklemede },
                    new Takim { Ad = "Kasımpaşa", KaptanKullaniciAdi = "caner", BasvuruTarihi = DateTime.Now.AddDays(-9), DurumId = inceleniyor },
                    new Takim { Ad = "Eyüpspor", KaptanKullaniciAdi = "caner", BasvuruTarihi = DateTime.Now.AddDays(-8), DurumId = onaylandi },
                    new Takim { Ad = "Antalyaspor", KaptanKullaniciAdi = "ahmet", BasvuruTarihi = DateTime.Now.AddDays(-7), DurumId = beklemede },
                    new Takim { Ad = "Konyaspor", KaptanKullaniciAdi = "mehmet", BasvuruTarihi = DateTime.Now.AddDays(-5), DurumId = inceleniyor },
                    new Takim { Ad = "Sivasspor", KaptanKullaniciAdi = "caner", BasvuruTarihi = DateTime.Now.AddDays(-4), DurumId = reddedildi, RedNedeni = "Eksik oyuncu sağlık raporu ve takım lisans belgesi." },
                    new Takim { Ad = "Alanyaspor", KaptanKullaniciAdi = "ahmet", BasvuruTarihi = DateTime.Now.AddDays(-2), DurumId = beklemede },
                    new Takim { Ad = "Kayserispor", KaptanKullaniciAdi = "caner", BasvuruTarihi = DateTime.Now.AddDays(-1), DurumId = reddedildi, RedNedeni = "Kadroda minimum 7 aktif oyuncu şartı sağlanmadı." }
                };

                db.Takimlar.AddRange(takimlar);
                db.SaveChanges();

                var gs = db.Takimlar.First(t => t.Ad == "Galatasaray");
                var fb = db.Takimlar.First(t => t.Ad == "Fenerbahçe");
                var bjk = db.Takimlar.First(t => t.Ad == "Beşiktaş");
                var ts = db.Takimlar.First(t => t.Ad == "Trabzonspor");
                var bfk = db.Takimlar.First(t => t.Ad == "Başakşehir FK");
                var sam = db.Takimlar.First(t => t.Ad == "Samsunspor");
                var goz = db.Takimlar.First(t => t.Ad == "Göztepe");
                var eyp = db.Takimlar.First(t => t.Ad == "Eyüpspor");

                db.Oyuncular.AddRange(
                    new Oyuncu { Ad = "Fernando Muslera", Mevki = "Kaleci", Formano = 1, MacSayisi = 5, Gol = 0, Asist = 0, TakimId = gs.Id },
                    new Oyuncu { Ad = "Mauro Icardi", Mevki = "Forvet", Formano = 9, MacSayisi = 5, Gol = 6, Asist = 2, TakimId = gs.Id },
                    new Oyuncu { Ad = "Victor Osimhen", Mevki = "Forvet", Formano = 45, MacSayisi = 4, Gol = 5, Asist = 3, TakimId = gs.Id },
                    new Oyuncu { Ad = "Barış Alper Yılmaz", Mevki = "Orta Saha", Formano = 53, MacSayisi = 5, Gol = 3, Asist = 4, TakimId = gs.Id },
                    new Oyuncu { Ad = "Dominik Livakovic", Mevki = "Kaleci", Formano = 40, MacSayisi = 5, Gol = 0, Asist = 0, TakimId = fb.Id },
                    new Oyuncu { Ad = "Edin Dzeko", Mevki = "Forvet", Formano = 9, MacSayisi = 5, Gol = 5, Asist = 2, TakimId = fb.Id },
                    new Oyuncu { Ad = "Dusan Tadic", Mevki = "Orta Saha", Formano = 10, MacSayisi = 5, Gol = 3, Asist = 6, TakimId = fb.Id },
                    new Oyuncu { Ad = "İrfan Can Kahveci", Mevki = "Orta Saha", Formano = 17, MacSayisi = 4, Gol = 2, Asist = 3, TakimId = fb.Id },
                    new Oyuncu { Ad = "Mert Günok", Mevki = "Kaleci", Formano = 34, MacSayisi = 4, Gol = 0, Asist = 0, TakimId = bjk.Id },
                    new Oyuncu { Ad = "Ciro Immobile", Mevki = "Forvet", Formano = 17, MacSayisi = 4, Gol = 5, Asist = 1, TakimId = bjk.Id },
                    new Oyuncu { Ad = "Rafa Silva", Mevki = "Orta Saha", Formano = 27, MacSayisi = 4, Gol = 3, Asist = 4, TakimId = bjk.Id },
                    new Oyuncu { Ad = "Gedson Fernandes", Mevki = "Orta Saha", Formano = 83, MacSayisi = 4, Gol = 2, Asist = 2, TakimId = bjk.Id },
                    new Oyuncu { Ad = "Uğurcan Çakır", Mevki = "Kaleci", Formano = 1, MacSayisi = 4, Gol = 0, Asist = 0, TakimId = ts.Id },
                    new Oyuncu { Ad = "Edin Visca", Mevki = "Orta Saha", Formano = 7, MacSayisi = 4, Gol = 2, Asist = 4, TakimId = ts.Id },
                    new Oyuncu { Ad = "Simon Banza", Mevki = "Forvet", Formano = 17, MacSayisi = 4, Gol = 4, Asist = 1, TakimId = ts.Id },
                    new Oyuncu { Ad = "Krzysztof Piatek", Mevki = "Forvet", Formano = 9, MacSayisi = 3, Gol = 4, Asist = 1, TakimId = bfk.Id },
                    new Oyuncu { Ad = "Deniz Türüç", Mevki = "Orta Saha", Formano = 23, MacSayisi = 3, Gol = 1, Asist = 3, TakimId = bfk.Id },
                    new Oyuncu { Ad = "Marius Mouandilmadji", Mevki = "Forvet", Formano = 9, MacSayisi = 3, Gol = 3, Asist = 1, TakimId = sam.Id },
                    new Oyuncu { Ad = "Zeki Yavru", Mevki = "Defans", Formano = 18, MacSayisi = 3, Gol = 1, Asist = 2, TakimId = sam.Id },
                    new Oyuncu { Ad = "Romulo Cardoso", Mevki = "Forvet", Formano = 79, MacSayisi = 2, Gol = 2, Asist = 1, TakimId = goz.Id },
                    new Oyuncu { Ad = "İsmail Köybaşı", Mevki = "Defans", Formano = 12, MacSayisi = 2, Gol = 0, Asist = 1, TakimId = goz.Id },
                    new Oyuncu { Ad = "Mame Thiam", Mevki = "Forvet", Formano = 9, MacSayisi = 3, Gol = 3, Asist = 1, TakimId = eyp.Id }
                );

                db.Maclar.AddRange(
                    new Mac { EvSahibiTakimId = gs.Id, EvSahibiTakimAdi = gs.Ad, DeplasmanTakimId = fb.Id, DeplasmanTakimAdi = fb.Ad, EvSahibiSkor = 3, DeplasmanSkor = 2, OynandiMi = true },
                    new Mac { EvSahibiTakimId = bjk.Id, EvSahibiTakimAdi = bjk.Ad, DeplasmanTakimId = ts.Id, DeplasmanTakimAdi = ts.Ad, EvSahibiSkor = 2, DeplasmanSkor = 2, OynandiMi = true },
                    new Mac { EvSahibiTakimId = gs.Id, EvSahibiTakimAdi = gs.Ad, DeplasmanTakimId = bjk.Id, DeplasmanTakimAdi = bjk.Ad, EvSahibiSkor = 2, DeplasmanSkor = 1, OynandiMi = true },
                    new Mac { EvSahibiTakimId = fb.Id, EvSahibiTakimAdi = fb.Ad, DeplasmanTakimId = ts.Id, DeplasmanTakimAdi = ts.Ad, EvSahibiSkor = 3, DeplasmanSkor = 1, OynandiMi = true },
                    new Mac { EvSahibiTakimId = bfk.Id, EvSahibiTakimAdi = bfk.Ad, DeplasmanTakimId = sam.Id, DeplasmanTakimAdi = sam.Ad, EvSahibiSkor = 1, DeplasmanSkor = 2, OynandiMi = true },
                    new Mac { EvSahibiTakimId = gs.Id, EvSahibiTakimAdi = gs.Ad, DeplasmanTakimId = ts.Id, DeplasmanTakimAdi = ts.Ad, OynandiMi = false },
                    new Mac { EvSahibiTakimId = fb.Id, EvSahibiTakimAdi = fb.Ad, DeplasmanTakimId = bjk.Id, DeplasmanTakimAdi = bjk.Ad, OynandiMi = false },
                    new Mac { EvSahibiTakimId = eyp.Id, EvSahibiTakimAdi = eyp.Ad, DeplasmanTakimId = bfk.Id, DeplasmanTakimAdi = bfk.Ad, OynandiMi = false }
                );
                db.SaveChanges();

                PuanTablosunuGuncelle(db);
            }
        }

        public static void PuanTablosunuGuncelle(VeriTabaniBaglantisi db)
        {
            var takimlar = db.Takimlar.Where(t => !t.IsDeleted).ToList();
            foreach (var takim in takimlar)
            {
                takim.Oynanan = 0;
                takim.Galibiyet = 0;
                takim.Beraberlik = 0;
                takim.Maglubiyet = 0;
                takim.Puan = 0;
            }

            var oynananMaclar = db.Maclar.Where(m => m.OynandiMi).ToList();
            foreach (var mac in oynananMaclar)
            {
                var ev = takimlar.FirstOrDefault(t => t.Id == mac.EvSahibiTakimId);
                var dep = takimlar.FirstOrDefault(t => t.Id == mac.DeplasmanTakimId);

                if (ev != null && dep != null && mac.EvSahibiSkor.HasValue && mac.DeplasmanSkor.HasValue)
                {
                    ev.Oynanan++;
                    dep.Oynanan++;

                    if (mac.EvSahibiSkor > mac.DeplasmanSkor)
                    {
                        ev.Galibiyet++;
                        ev.Puan += 3;
                        dep.Maglubiyet++;
                    }
                    else if (mac.DeplasmanSkor > mac.EvSahibiSkor)
                    {
                        dep.Galibiyet++;
                        dep.Puan += 3;
                        ev.Maglubiyet++;
                    }
                    else
                    {
                        ev.Beraberlik++;
                        dep.Beraberlik++;
                        ev.Puan += 1;
                        dep.Puan += 1;
                    }
                }
            }

            db.SaveChanges();
        }
    }
}
