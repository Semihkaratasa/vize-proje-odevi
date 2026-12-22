namespace vize_proje_ödevi_20_.Models
{
    public class DashboardViewModel
    {
        public int ToplamTakimSayisi { get; set; }
        public int OnayliTakimSayisi { get; set; }
        public int BekleyenTakimSayisi { get; set; }
        public int ReddedilenTakimSayisi { get; set; }
        public int ToplamOyuncuSayisi { get; set; }
        public int ToplamMacSayisi { get; set; }
        public int OynananMacSayisi { get; set; }
        public int ToplamBelgeSayisi { get; set; }
        public int SilinenKayitSayisi { get; set; }

        public List<TakimListeViewModel> SonEklenenTakimlar { get; set; } = new();
        public List<TakimListeViewModel> LiderlikTablosu { get; set; } = new();
        public List<Mac> SonMaclar { get; set; } = new();
    }
}
