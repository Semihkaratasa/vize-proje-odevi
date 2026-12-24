namespace vize_proje_ödevi_20_.Models
{
    public class TakimListeViewModel
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string KaptanKullaniciAdi { get; set; } = string.Empty;
        public DateTime BasvuruTarihi { get; set; }
        public int DurumId { get; set; }
        public string DurumAdi { get; set; } = string.Empty;
        public string RozetRengi { get; set; } = string.Empty;
        public string? RedNedeni { get; set; }
        public string? Aciklama { get; set; }
        public int YuklenenBelgeSayisi { get; set; }
        public int Oynanan { get; set; }
        public int Galibiyet { get; set; }
        public int Beraberlik { get; set; }
        public int Maglubiyet { get; set; }
        public int Puan { get; set; }
    }
}