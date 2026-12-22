namespace vize_proje_ödevi_20_.Models
{
    public class YuklenenBelge
    {
        public int Id { get; set; }
        public int TakimId { get; set; }
        public Takim? Takim { get; set; }
        public string OrijinalDosyaAdi { get; set; } = string.Empty;
        public string KayitliDosyaYolu { get; set; } = string.Empty;
        public DateTime YuklenmeTarihi { get; set; } = DateTime.Now;
        public string YukleyenKullanici { get; set; } = string.Empty;
    }
}
