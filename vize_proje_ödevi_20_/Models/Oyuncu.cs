using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace vize_proje_ödevi_20_.Models
{
    public class Oyuncu
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Oyuncu adı zorunludur.")]
        [StringLength(100)]
        public string Ad { get; set; } = string.Empty;

        public int MacSayisi { get; set; } = 0;
        public int Gol { get; set; } = 0;
        public int Asist { get; set; } = 0;

        // Görünüm ve Controller uyumluluğu için eşlenmiş (NotMapped) özellikler
        [NotMapped]
        public string AdSoyad { get => Ad; set => Ad = value; }

        [NotMapped]
        public int OynadigiMacSayisi { get => MacSayisi; set => MacSayisi = value; }

        [NotMapped]
        public int GolSayisi { get => Gol; set => Gol = value; }

        [NotMapped]
        public int AsistSayisi { get => Asist; set => Asist = value; }

        [Required(ErrorMessage = "Mevki zorunludur.")]
        [StringLength(50)]
        public string Mevki { get; set; } = "Forvet";

        public int Formano { get; set; }

        public int? TakimId { get; set; }
        public Takim? Takim { get; set; }

        // Soft Delete (Geçici Silme) alanları
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }
    }
}
