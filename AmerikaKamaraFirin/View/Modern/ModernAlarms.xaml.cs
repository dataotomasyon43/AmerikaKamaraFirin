using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace AmerikaKamaraFirin.View.Modern
{
    /// <summary>
    /// Modern alarm sayfası. Kaynaklar ve temizleme işlemi klasik Alarms ile aynıdır.
    /// </summary>
    public partial class ModernAlarms : Page
    {
        public sealed record AlarmSatiri(string Zaman, string Mesaj);

        private string? gosterilenIcerik;

        public ModernAlarms()
        {
            InitializeComponent();
            txtTemizle.Text = AmerikaKamaraFirin.Resources.Temizle.ToUpper(CultureInfo.CurrentUICulture);
            TimerAction();
        }

        public void TimerAction()
        {
            string icerik = Globals.HataIcerigi;
            btnTemizle.Visibility = icerik != "" ? Visibility.Visible : Visibility.Collapsed;

            // Değişmediyse listeyi yenileme (kaydırma konumu korunur).
            if (icerik == gosterilenIcerik) return;
            gosterilenIcerik = icerik;

            lstAktif.ItemsSource = icerik.Split('/')
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(Satir)
                .ToList();
        }

        /// <summary>Kayıt biçimi: "yyyy-MM-dd HH:mm:ss - mesaj" (Globals.UpdateStatus).</summary>
        private static AlarmSatiri Satir(string metin)
        {
            metin = metin.Trim();
            int ayrac = metin.IndexOf(" - ", StringComparison.Ordinal);
            if (ayrac > 0 && DateTime.TryParseExact(metin.Substring(0, ayrac), "yyyy-MM-dd HH:mm:ss",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var zaman))
            {
                return new AlarmSatiri(zaman.ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture), metin.Substring(ayrac + 3));
            }

            return new AlarmSatiri("", metin);
        }

        private void GecmisYukle()
        {
            string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "status_log.txt");

            if (!File.Exists(logPath))
            {
                lstGecmis.ItemsSource = new[] { new AlarmSatiri("", AmerikaKamaraFirin.Resources.logyok) };
                return;
            }

            // En yeni kayıt üstte.
            lstGecmis.ItemsSource = File.ReadAllLines(logPath)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Reverse()
                .Select(Satir)
                .ToList();
        }

        private void btnSekme_Click(object sender, RoutedEventArgs e)
        {
            bool gecmis = sender == btnGecmis;
            btnAktif.Tag = gecmis ? null : "Active";
            btnGecmis.Tag = gecmis ? "Active" : null;
            aktifAlan.Visibility = gecmis ? Visibility.Collapsed : Visibility.Visible;
            lstGecmis.Visibility = gecmis ? Visibility.Visible : Visibility.Collapsed;

            if (gecmis)
                GecmisYukle();
        }

        private async void btnTemizle_Click(object sender, RoutedEventArgs e)
        {
            FirinKontrol.HataReset();

            var msg = new Message(AmerikaKamaraFirin.Resources.hata_icerigi_gunluge_kaydedildi);
            await msg.ShowWithTimeout(1000);
            Globals.HataIcerigi = "";
            TimerAction();
        }
    }
}
