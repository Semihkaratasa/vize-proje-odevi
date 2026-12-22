namespace vize_proje_ödevi_20_.Models
{
    public class Kullanici
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string KullaniciAdi { get; set; } = string.Empty;
        public string SifreHash { get; set; } = string.Empty;
        public int RolId { get; set; }
        public string RolAdi { get; set; } = "Kullanici";
    }
}