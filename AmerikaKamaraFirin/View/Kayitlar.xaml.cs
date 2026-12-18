using System.IO;
using System.Windows.Controls;

namespace AmerikaKamaraFirin.View
{
    /// <summary>Geçmiş çalışmalar (CalismaKayitlari.csv). Dosya değişince liste yenilenir.</summary>
    public partial class Kayitlar : Page
    {
        private DateTime sonYazma = DateTime.MinValue;

        public Kayitlar()
        {
            InitializeComponent();
            TimerAction();
        }

        public void TimerAction()
        {
            string yol = SureTakip.KayitYolu;
            DateTime yazma = File.Exists(yol) ? File.GetLastWriteTime(yol) : DateTime.MinValue;
            if (yazma == sonYazma && lstKayit.ItemsSource != null) return;
            sonYazma = yazma;

            var liste = SureTakip.KayitlariOku();
            lstKayit.ItemsSource = liste;
            txtAdet.Text = liste.Count == 0 ? AmerikaKamaraFirin.Resources.kayit_yok : $"{liste.Count} {AmerikaKamaraFirin.Resources.kayit_adet}";
        }
    }
}
