using System.ComponentModel.DataAnnotations;

namespace vize_proje_ödevi_20_.Models
{
    public class KayitOlViewModel
    {
        [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kullanıcı adı veya e-posta zorunludur.")]
        public string KullaniciAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [MinLength(3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
        public string Sifre { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
        [Compare("Sifre", ErrorMessage = "Girilen şifreler birbiriyle eşleşmiyor.")]
        public string SifreTekrar { get; set; } = string.Empty;
    }
}