using System.ComponentModel.DataAnnotations;

namespace vize_proje_ödevi_20_.Models
{
    public class Takim
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Takım adı zorunludur.")]
        [StringLength(100)]
        public string Ad { get; set; } = string.Empty;

        [StringLength(100)]
        public string KaptanKullaniciAdi { get; set; } = string.Empty;

        public DateTime BasvuruTarihi { get; set; } = DateTime.Now;

        public int DurumId { get; set; } = 1;
        public DurumReferans? Durum { get; set; }

        [StringLength(500)]
        public string? RedNedeni { get; set; }

        [StringLength(500)]
        public string? Aciklama { get; set; }

        public int Oynanan { get; set; } = 0;
        public int Galibiyet { get; set; } = 0;
        public int Beraberlik { get; set; } = 0;
        public int Maglubiyet { get; set; } = 0;
        public int Puan { get; set; } = 0;

        // Soft Delete (Geçici Silme) alanları
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        // İlişkili koleksiyonlar
        public ICollection<Oyuncu> Oyuncular { get; set; } = new List<Oyuncu>();
        public ICollection<YuklenenBelge> Belgeler { get; set; } = new List<YuklenenBelge>();
    }
}
