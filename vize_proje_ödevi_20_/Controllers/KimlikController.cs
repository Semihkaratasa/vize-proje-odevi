using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using vize_proje_ödevi_20_.Araclar;
using vize_proje_ödevi_20_.Models;
using vize_proje_ödevi_20_.Veri;

namespace vize_proje_ödevi_20_.Controllers
{
    public class KimlikController : Controller
    {
        private readonly VeriTabaniBaglantisi _db;

        public KimlikController(VeriTabaniBaglantisi db)
        {
            _db = db;
        }

        [HttpGet]
        public IActionResult GirisYap() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GirisYap(string kullaniciAdi, string sifre)
        {
            if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrWhiteSpace(sifre))
            {
                ViewBag.Hata = "Lütfen tüm alanları doldurunuz.";
                return View();
            }

            string girilenSifreHash = SifreYardimcisi.HashOlustur(sifre);
            var kullanici = await _db.Kullanicilar
                .FirstOrDefaultAsync(k => k.KullaniciAdi == kullaniciAdi && k.SifreHash == girilenSifreHash);

            if (kullanici != null)
            {
                var haklar = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, kullanici.KullaniciAdi),
                    new Claim("AdSoyad", kullanici.AdSoyad),
                    new Claim(ClaimTypes.Role, kullanici.RolAdi)
                };

                var kimlik = new ClaimsIdentity(haklar, CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(kimlik));

                return RedirectToAction("Index", "AnaSayfa");
            }

            ViewBag.Hata = "Kullanıcı adı veya şifre hatalı!";
            return View();
        }

        [HttpGet]
        public IActionResult KayitOl() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KayitOl(KayitOlViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (await _db.Kullanicilar.AnyAsync(k => k.KullaniciAdi == model.KullaniciAdi))
            {
                ModelState.AddModelError("KullaniciAdi", "Bu kullanıcı adı zaten alınmış.");
                return View(model);
            }

            var standartRol = await _db.Roller.FirstAsync(r => r.RolAdi == "Kullanici");
            var yeniKullanici = new Kullanici
            {
                AdSoyad = model.AdSoyad,
                KullaniciAdi = model.KullaniciAdi,
                SifreHash = SifreYardimcisi.HashOlustur(model.Sifre),
                RolId = standartRol.Id,
                RolAdi = standartRol.RolAdi
            };

            _db.Kullanicilar.Add(yeniKullanici);
            await _db.SaveChangesAsync();

            TempData["Basari"] = "Kayıt işleminiz tamamlandı. Giriş yapabilirsiniz.";
            return RedirectToAction("GirisYap");
        }

        public async Task<IActionResult> CikisYap()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("GirisYap");
        }

        public IActionResult ErisimReddedildi() => View();
    }
}
