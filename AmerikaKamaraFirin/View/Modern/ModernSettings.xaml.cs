using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace AmerikaKamaraFirin.View.Modern
{
    /// <summary>
    /// Modern ayarlar sayfası. Sınırlar, PLC yazımları ve servis şifresi klasik Settings ile aynıdır.
    /// </summary>
    public partial class ModernSettings : Page
    {
        public ModernSettings()
        {
            InitializeComponent();
            btnTemaKlasik.Content = AmerikaKamaraFirin.Resources.tema_klasik.ToUpper(CultureInfo.CurrentUICulture);
            btnTemaModern.Content = AmerikaKamaraFirin.Resources.tema_modern.ToUpper(CultureInfo.CurrentUICulture);
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            ServisAlanlari(Visibility.Collapsed);

            btnFrekans.Content = Plc.w_surucuFrekans.ToString();
            btnMinTemp.Content = Plc.w_minTemp.ToString();
            btnTempFark.Content = Plc.w_tcfarkhata.ToString();

            TemaDurumuGuncelle();
        }

        public void TimerAction()
        {
            TemaDurumuGuncelle();
        }

        private void ServisAlanlari(Visibility gorunum)
        {
            satirMinTemp.Visibility = gorunum;
            satirTempFark.Visibility = gorunum;
            satirGuncelle.Visibility = gorunum;
            txtSurum.Text = "v" + GuncellemeServisi.MevcutSurum;
        }

        private void TemaDurumuGuncelle()
        {
            bool kilitli = TemaServisi.Kilitli;
            btnTemaKlasik.IsEnabled = !kilitli;
            btnTemaModern.IsEnabled = !kilitli;

            Secim(btnTemaKlasik, TemaServisi.Secili == TemaServisi.Klasik);
            Secim(btnTemaModern, TemaServisi.Secili == TemaServisi.Modern);

            txtTemaAciklama.Text = kilitli ? AmerikaKamaraFirin.Resources.tema_kilitli : AmerikaKamaraFirin.Resources.m_temaYenidenAcilir;
            txtTemaAciklama.SetResourceReference(TextBlock.ForegroundProperty, kilitli ? "WarningColor" : "SecondaryText");
        }

        private static void Secim(Button buton, bool secili)
        {
            buton.Tag = secili ? "Active" : null;
            buton.SetResourceReference(ForegroundProperty, secili ? "AccentText" : "PrimaryText");
        }

        private void deger_Click(object sender, RoutedEventArgs e)
        {
            var buton = (Button)sender;
            int max = buton == btnFrekans ? 60 : buton == btnMinTemp ? 900 : 200;
            string eski = buton.Content?.ToString() ?? "";

            var num = new Numpad(eski, 0, max);
            if (num.ShowDialog() != true || num.GirilenMetin == eski) return;

            buton.Content = num.GirilenMetin;
            ushort deger = ushort.TryParse(num.GirilenMetin, out var val) ? val : (ushort)0;

            if (buton == btnFrekans) FirinKontrol.PompaHiziYaz(deger);
            else if (buton == btnMinTemp) FirinKontrol.MinTempYaz(deger);
            else FirinKontrol.TempFarkYaz(deger);
        }

        private void btnTemaKlasik_Click(object sender, RoutedEventArgs e)
        {
            TemaServisi.Degistir(TemaServisi.Klasik);
        }

        private void btnTemaModern_Click(object sender, RoutedEventArgs e)
        {
            TemaServisi.Degistir(TemaServisi.Modern);
        }

        private async void btnGuncelle_Click(object sender, RoutedEventArgs e)
        {
            if (FirinMesgul()) return;

            btnGuncelle.IsEnabled = false;
            try
            {
                txtGuncelleme.Text = AmerikaKamaraFirin.Resources.m_denetleniyor;
                var yeni = await GuncellemeServisi.Denetle();
                if (yeni == null)
                {
                    txtGuncelleme.Text = AmerikaKamaraFirin.Resources.m_guncel;
                    return;
                }

                txtGuncelleme.Text = "v" + yeni.Value.Surum;
                var cevap = MessageBox.Show(string.Format(AmerikaKamaraFirin.Resources.m_guncellensinMi, yeni.Value.Surum),
                    AmerikaKamaraFirin.Resources.m_guncelle, MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (cevap != MessageBoxResult.Yes || FirinMesgul()) return;

                txtGuncelleme.Text = AmerikaKamaraFirin.Resources.m_indiriliyor;
                await GuncellemeServisi.IndirVeKur(yeni.Value.Adres);
                Application.Current.Shutdown();
            }
            catch (Exception ex)
            {
                txtGuncelleme.Text = AmerikaKamaraFirin.Resources.m_guncellemeHatasi + " " + ex.Message;
            }
            finally
            {
                btnGuncelle.IsEnabled = true;
            }
        }

        /// <summary>Güncelleme programı yeniden başlattığı için fırın çalışırken yapılmaz.</summary>
        private bool FirinMesgul()
        {
            if (!TemaServisi.Kilitli) return false;
            txtGuncelleme.Text = AmerikaKamaraFirin.Resources.m_guncellemeKilitli;
            return true;
        }

        private void btnServis_Click(object sender, RoutedEventArgs e)
        {
            var num = new Numpad("", 0, 9999);
            if (num.ShowDialog() == true && num.GirilenMetin == Settings.ServisSifresi)
                ServisAlanlari(Visibility.Visible);
        }
    }
}
