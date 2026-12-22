namespace vize_proje_ödevi_20_.Models
{
    public class Mac
    {
        public int Id { get; set; }
        public int EvSahibiTakimId { get; set; }
        public string EvSahibiTakimAdi { get; set; } = string.Empty;
        public int DeplasmanTakimId { get; set; }
        public string DeplasmanTakimAdi { get; set; } = string.Empty;
        public int? EvSahibiSkor { get; set; }
        public int? DeplasmanSkor { get; set; }
        public bool OynandiMi { get; set; } = false;
    }
}