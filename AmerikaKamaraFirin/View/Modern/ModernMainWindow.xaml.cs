using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace AmerikaKamaraFirin.View.Modern
{
    /// <summary>
    /// Modern tema ana penceresi. Zamanlayıcılar ve görevleri klasik MainWindow ile aynıdır.
    /// </summary>
    public partial class ModernMainWindow : Window
    {
        private const string GunesSimgesi = "M16,12 A4,4 0 1 1 8,12 A4,4 0 1 1 16,12 M12,2 L12,4 M12,20 L12,22 M2,12 L4,12 M20,12 L22,12 M5,5 L6.5,6.5 M17.5,17.5 L19,19 M19,5 L17.5,6.5 M6.5,17.5 L5,19";
        private const string AySimgesi = "M20,14 A8.5,8.5 0 1 1 10,4 A7,7 0 0 0 20,14 Z";

        private DispatcherTimer UItimer;
        private Timer ThreadTimer;

        bool ilkacilis = true;
        bool acikTema;
        string? gizlenenHata;
        bool gizlenirkenSiren;

        public ModernMainWindow()
        {
            FirinKontrol.AktifReceteYukle();
            InitializeComponent();
            TemaUygula(MainPage.GetSetting("ModernAcik") == 1);
            Pages.Navigated += (s, e) =>
            {
                TemaSayfayaUygula(e.Content);
                AlarmCubuguGuncelle();
            };
            Pages.Navigate(new ModernMainPage());
            Loaded += ModernMainWindow_Loaded;
            if (!App.GelistirmeKlasoru)
                this.WindowState = WindowState.Maximized;
        }

        private void ModernMainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            UItimer = new DispatcherTimer();
            UItimer.Interval = TimeSpan.FromMilliseconds(700);
            UItimer.Tick += UItimerTick;
            UItimer.Start();

            if (File.Exists("lang.txt"))
            {
                string currentLang = File.ReadAllText("lang.txt").Trim();
                foreach (ComboBoxItem item in cmbLanguage.Items)
                {
                    if ((item.Tag as string) == currentLang)
                    {
                        cmbLanguage.SelectedItem = item;
                        break;
                    }
                }
            }

            ThreadTimer = new Timer(ThreadTimerTick, null, 0, 300);
            ilkacilis = false;
            Plc.plcoku = true;
        }

        private void ThreadTimerTick(object? state)
        {
            if (!Config.Plc.Connected || !Globals.plcConnected)
                Plc.PlcConnect();
            else
                Plc.PlcCycle();
        }

        private void UItimerTick(object? sender, EventArgs e)
        {
            var simdi = DateTime.Now;
            txtSaat.Text = simdi.ToString("HH:mm:ss");
            txtTarih.Text = simdi.ToString("dd.MM.yyyy  dddd", System.Globalization.CultureInfo.CurrentUICulture);
            AlarmCubuguGuncelle();

            if (FirinKontrol.Tik())
                new Message(AmerikaKamaraFirin.Resources.receteTamam).Show();

            var currentPage = Pages.Content as dynamic;
            if (currentPage != null && currentPage?.GetType().GetMethod("TimerAction") != null)
            {
                currentPage?.TimerAction();
            }

            int kalan = (Plc.r_butonBasmaTime - Plc.r_butonTime) / 1000;
            if (Plc.r_butonTime > 0 && kalan >= 0 && kalan <= 10)
            {
                lbl_geriSayim.Text = kalan.ToString();
                lbl_geriSayim.Visibility = Visibility.Visible;
            }
            else
            {
                lbl_geriSayim.Visibility = Visibility.Hidden;
            }
        }

        private void AlarmCubuguGuncelle()
        {
            // Kapatılan kutu, yeni bir alarm gelene veya siren yeniden başlayana kadar gizli kalır. Alarmlar sayfasında gösterilmez.
            bool gizli = gizlenenHata == Globals.HataIcerigi && (!Plc.r_siren || gizlenirkenSiren);
            bool alarmVar = Globals.HataIcerigi != "" || Plc.r_siren;
            alarmCubugu.Visibility = alarmVar && !gizli && Pages.Content is not ModernAlarms ? Visibility.Visible : Visibility.Collapsed;
            btnSiren.Visibility = Plc.r_siren ? Visibility.Visible : Visibility.Collapsed;

            // Kayıt biçimi: "/yyyy-MM-dd HH:mm:ss - mesaj" (Globals.UpdateStatus)
            string ad = Globals.HataIcerigi.Split('/').LastOrDefault(s => !string.IsNullOrWhiteSpace(s))?.Trim() ?? "";
            string saat = "";
            int ayrac = ad.IndexOf(" - ", StringComparison.Ordinal);
            if (ayrac > 0 && DateTime.TryParse(ad.Substring(0, ayrac), out var zaman))
            {
                ad = ad.Substring(ayrac + 3);
                saat = zaman.ToString("HH:mm");
            }

            txtAlarmAdi.Text = ad != "" ? ad : AmerikaKamaraFirin.Resources.m_alarmlar;
            txtAlarmSaati.Text = saat;
        }

        private void btnAlarmGizle_Click(object sender, RoutedEventArgs e)
        {
            gizlenenHata = Globals.HataIcerigi;
            gizlenirkenSiren = Plc.r_siren;
            AlarmCubuguGuncelle();
        }

        private void alarmMetni_Click(object sender, MouseButtonEventArgs e)
        {
            btnNavbar_Click(btnAlarms, e);
        }

        private void TemaUygula(bool acik)
        {
            acikTema = acik;
            Resources.MergedDictionaries[0] = TemaSozlugu();
            TemaSayfayaUygula(Pages.Content);
            // Koyu temada güneş (açığa geç), açık temada ay.
            temaSimge.Data = Geometry.Parse(acik ? AySimgesi : GunesSimgesi);
        }

        private ResourceDictionary TemaSozlugu() => new ResourceDictionary
        {
            Source = new Uri($"/AmerikaKamaraFirin;component/View/Modern/Temalar/{(acikTema ? "Acik" : "Koyu")}.xaml", UriKind.Relative)
        };

        /// <summary>
        /// Frame içindeki sayfa pencere kaynaklarını görmediği için tema sayfanın kendi
        /// MergedDictionaries[0] konumuna yazılır (modern sayfaların ortak düzeni).
        /// </summary>
        private void TemaSayfayaUygula(object? icerik)
        {
            if (icerik is Page p && p.Resources.MergedDictionaries.Count > 0)
                p.Resources.MergedDictionaries[0] = TemaSozlugu();
        }

        private void btnTema_Click(object sender, RoutedEventArgs e)
        {
            TemaUygula(!acikTema);
            MainPage.SetSetting("ModernAcik", acikTema ? 1 : 0);
        }

        private void btnNavbar_Click(object sender, RoutedEventArgs e)
        {
            foreach (var btn in new[] { btnMainPage, btnAlarms, btnRecipe, btnKayitlar })
                btn.Tag = btn == sender ? "Active" : null;
            btnSettings.Tag = sender == btnSettings ? "Active" : null;

            if (sender == btnMainPage)
                Pages.Navigate(new ModernMainPage());
            else if (sender == btnAlarms)
                Pages.Navigate(new ModernAlarms());
            else if (sender == btnRecipe)
                Pages.Navigate(new ModernRecipe());
            else if (sender == btnKayitlar)
                Pages.Navigate(new ModernKayitlar());
            else
                Pages.Navigate(new ModernSettings());
        }

        private void Image_MouseDown(object sender, MouseButtonEventArgs e)
        {
            this.Close();
        }

        private void cmbLanguage_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ilkacilis) return;
            if (cmbLanguage.SelectedItem is ComboBoxItem selectedItem && selectedItem.Tag is string cultureCode)
            {
                File.WriteAllText("lang.txt", cultureCode);
                TemaServisi.YenidenBaslat();
            }
        }

        private void btnSiren_Click(object sender, RoutedEventArgs e)
        {
            FirinKontrol.SirenSustur();
        }

        private async void btnReset_Click(object sender, RoutedEventArgs e)
        {
            // Alarms.ResetAlarm_Click ile aynı iş.
            FirinKontrol.HataReset();

            var msg = new Message(AmerikaKamaraFirin.Resources.hata_icerigi_gunluge_kaydedildi);
            await msg.ShowWithTimeout(1000);
            Globals.HataIcerigi = "";
        }
    }
}
