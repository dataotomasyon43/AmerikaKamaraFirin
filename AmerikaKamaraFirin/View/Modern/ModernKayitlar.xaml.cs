using System.IO;
using System.Windows.Controls;

namespace AmerikaKamaraFirin.View.Modern
{
    /// <summary>Geçmiş çalışmalar (CalismaKayitlari.csv). Dosya değişince liste yenilenir.</summary>
    public partial class ModernKayitlar : Page
    {
        private DateTime sonYazma = DateTime.MinValue;

        public ModernKayitlar()
        {
            InitializeComponent();
            TimerAction();

            // Satıra dokununca o çalışmanın trendi açılır; parmakla kaydırma (10 px'ten fazla hareket) açmaz.
            System.Windows.Point? basilan = null;
            lstKayit.PreviewMouseLeftButtonDown += (_, e) => basilan = e.GetPosition(lstKayit);
            lstKayit.PreviewMouseLeftButtonUp += (_, e) =>
            {
                if (basilan is not System.Windows.Point b) return;
                basilan = null;
                if ((e.GetPosition(lstKayit) - b).Length > 10) return;
                if ((e.OriginalSource as System.Windows.FrameworkElement)?.DataContext is SureTakip.CalismaKaydi kayit)
                    AmerikaKamaraFirin.View.TrendPenceresi.Ac(this, kayit);
            };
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
