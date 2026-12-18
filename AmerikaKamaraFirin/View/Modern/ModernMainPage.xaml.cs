using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Path = System.IO.Path;
using Res = AmerikaKamaraFirin.Resources;

namespace AmerikaKamaraFirin.View.Modern
{
    /// <summary>
    /// Modern ana sayfa. Davranış klasik MainPage ile aynıdır; yalnız görünüm farklıdır.
    /// PLC işleri yalnız FirinKontrol üzerinden yapılır.
    /// </summary>
    public partial class ModernMainPage : Page
    {
        private const string GorselYolu = "pack://application:,,,/View/Modern/images/";

        private readonly Polyline polylineLiveTemp1 = new Polyline();
        private readonly Polyline polylineLiveTemp2 = new Polyline();

        // Kapı görseli her tikte yeniden yüklenmesin diye son durum tutulur.
        private string? solKapiGorsel;
        private string? sagKapiGorsel;

        public ModernMainPage()
        {
            InitializeComponent();
            comboBox.SelectionChanged += (s, e) => KaydetUyarisiGuncelle();

            var kultur = CultureInfo.CurrentUICulture;
            txtKaydet.Text = Res.kaydet.Trim().ToUpper(kultur);
            runHedefEtiket.Text = Etiket(Res.hedef_sicaklik);
            runSureEtiket.Text = Etiket(Res.sure);
            runBacaEtiket.Text = Etiket(Res.baca_aciklik);
        }

        private static string Etiket(string metin)
        {
            // Klasik metinlerdeki çift boşluk ve sondaki ':' temizlenir.
            string s = string.Join(" ", metin.Split(' ', StringSplitOptions.RemoveEmptyEntries)).TrimEnd(':', ' ');
            return s + " ";
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            // Klasik MainPage.Page_Loaded ile aynı sıra.
            txtDamper1.Text = MainPage.GetSetting("Damper1").ToString();
            txtDamper2.Text = MainPage.GetSetting("Damper2").ToString();

            LoadRecipe();
            CreateTrendCanvas();

            LoadLiveDataFromJson();
            DrawOldDataOnGraph();
            KaydetUyarisiGuncelle();
        }

        public void TimerAction()
        {
            // ---- Fırın durumu, hedef satırı, kilitler ----
            bool durduruldu = !Plc.r_firinDurum && Plc.r_total_elapsed_time == 0;
            string durumBaslik = Res.Machine_Statu.Replace(" :", ":");

            if (Plc.r_firinDurum)
            {
                txtDurum.Text = $"{durumBaslik} {Res.calisiyor} ({Res.adim.Trim()}: {Plc.r_step})";
                txtDurum.SetResourceReference(TextBlock.ForegroundProperty, "OkColor");
            }
            else if (durduruldu)
            {
                txtDurum.Text = $"{durumBaslik} {Res.durduruldu}";
                txtDurum.SetResourceReference(TextBlock.ForegroundProperty, "ErrorColor");
            }
            else
            {
                txtDurum.Text = $"{durumBaslik} {Res.durakladi}";
                txtDurum.SetResourceReference(TextBlock.ForegroundProperty, "WarningColor");
            }

            HedefSatiriGuncelle(durduruldu);

            // Klepe kutuları çalışırken kilitli; reçete listesi ve KAYDET yalnız durmuşken açık (klasikle aynı).
            btnDamper1.IsEnabled = !Plc.r_firinDurum;
            btnDamper2.IsEnabled = !Plc.r_firinDurum;
            if (Plc.r_firinDurum)
            {
                comboBox.IsEnabled = false;
                btnReceteSec.IsEnabled = false;
            }
            else if (durduruldu)
            {
                comboBox.IsEnabled = true;
                btnReceteSec.IsEnabled = true;
            }

            // ---- Süreler ----
            SureTakip.TabloyuDoldur(this, Visibility.Collapsed, (o, duraklamada) =>
                SureTakip.RenkAnahtari(o, duraklamada ? "WarningColor" : SureTakip.Ad(o) == "txtDuraklamaEtiket" ? "SecondaryText" : "PrimaryText"));
            // Çalışırken reçete seçimi zaten kilitli: yerini süre panosu alır, reçete adı panonun başında yazar.
            var secimGorunum = SureTakip.Durduruldu ? Visibility.Visible : Visibility.Collapsed;
            txtReceteSec.Visibility = secimGorunum;
            comboBox.Visibility = secimGorunum;
            btnReceteSec.Visibility = secimGorunum;

            // ---- Akımlar ----
            lblG1Akim.Text = Plc.r_akim1Ort + " A";
            lblG2Akim.Text = Plc.r_akim2Ort + " A";

            // ---- Kapı görselleri (klasikteki koşullar) ----
            string? sol = KapiGorsel("sol", Plc.r_solKapiAssada, Plc.r_solKapiYukarda, Plc.r_solKapiAcik, Plc.r_solKapiKapali);
            if (sol != null && sol != solKapiGorsel)
            {
                solkapi.Source = new BitmapImage(new Uri(GorselYolu + sol));
                solKapiGorsel = sol;
            }
            string? sag = KapiGorsel("sag", Plc.r_sagKapiAssada, Plc.r_sagKapiYukarda, Plc.r_sagKapiAcik, Plc.r_sagKapiKapali);
            if (sag != null && sag != sagKapiGorsel)
            {
                sagkapi.Source = new BitmapImage(new Uri(GorselYolu + sag));
                sagKapiGorsel = sag;
            }

            // ---- Adım yükleme ve canlı grafik ----
            if (Plc.plcokundu && Plc.r_firinDurum)
            {
                double toplamSure = Globals.seciliRecete?.Adimlar?.Sum(a => a.SureDakika) * 60 ?? 3600;
                Plc.UpdateLiveTempData(toplamSure);
                LiveTemp();
            }

            // ---- Kapı buton renkleri: konumda = gri, komut = turuncu, diğer = yeşil ----
            KapiButonRenk(btnSagKapat, Plc.w_sagdoorclose, Plc.r_sagKapiKapali);
            KapiButonRenk(btnSagAc, Plc.w_sagdooropen, Plc.r_sagKapiAcik);
            KapiButonRenk(btnSagYukari, Plc.w_sagdoorup, Plc.r_sagKapiYukarda);
            KapiButonRenk(btnSagAsagi, Plc.w_sagdoordown, Plc.r_sagKapiAssada);

            KapiButonRenk(btnSolKapat, Plc.w_soldoorclose, Plc.r_solKapiKapali);
            KapiButonRenk(btnSolAc, Plc.w_soldooropen, Plc.r_solKapiAcik);
            KapiButonRenk(btnSolYukari, Plc.w_soldoorup, Plc.r_solKapiYukarda);
            KapiButonRenk(btnSolAsagi, Plc.w_soldoordown, Plc.r_solKapiAssada);

            // ---- Klepeler ----
            SolKlepeRotate.Angle = (Plc.r_damper1 / 2) * -1;
            SagKlepeRotate.Angle = (Plc.r_damper3 / 2);
            lblDamper1.Text = Plc.r_damper1 + "%";
            lblDamper2.Text = Plc.r_damper3 + "%";

            // ---- Sıcaklıklar ----
            lbl_tc1.Text = Plc.r_Tc1 + " °C";
            lbl_tc2.Text = Plc.r_Tc2 + " °C";
            lbl_tc1recete.Text = Plc.r_Tc1recete + " °C";
            lbl_tc2recete.Text = Plc.r_Tc2recete + " °C";
        }

        /// <summary>
        /// Hedef/süre/baca satırı. Durdurulmuşken gizli. r_step reçete dışındaysa boş bırakılır.
        /// </summary>
        private void HedefSatiriGuncelle(bool durduruldu)
        {
            var adimlar = Globals.seciliRecete?.Adimlar;
            int step = Plc.r_step;
            if (durduruldu || adimlar == null || step < 0 || step >= adimlar.Count)
            {
                txtHedefSatiri.Visibility = Visibility.Hidden;
                return;
            }

            var adim = adimlar[step];
            runHedef.Text = $"{adim.HedefSicaklik1} - {adim.HedefSicaklik2}";
            runSure.Text = adim.SureDakika.ToString();
            runBaca.Text = $"{adim.BacaAciklik1} - {adim.BacaAciklik2}";
            txtHedefSatiri.Visibility = Visibility.Visible;
        }

        private static string SureYaz(int saniye)
        {
            if (saniye < 0) saniye = 0;
            TimeSpan t = TimeSpan.FromSeconds(saniye);
            return $"{(int)t.TotalHours:D2}:{t.Minutes:D2}:{t.Seconds:D2}";
        }

        private static string? KapiGorsel(string taraf, bool assada, bool yukarda, bool acik, bool kapali)
        {
            if (assada && kapali) return taraf + "kapaliassa.png";
            if (assada && acik) return taraf + "acikassa.png";
            if (yukarda && kapali) return taraf + "kapaliyukari.png";
            if (yukarda && acik) return taraf + "acikyukari.png";
            return null; // klasikteki gibi: hiçbir koşul yoksa görsel değişmez
        }

        private static void KapiButonRenk(Button btn, bool komut, bool konumda)
        {
            if (konumda)
            {
                btn.SetResourceReference(Control.ForegroundProperty, "SecondaryText");
                btn.Tag = null;
            }
            else if (komut)
            {
                btn.SetResourceReference(Control.ForegroundProperty, "AccentText");
                btn.Tag = "Active";
            }
            else
            {
                btn.SetResourceReference(Control.ForegroundProperty, "OkColor");
                btn.Tag = null;
            }
        }

        private static void KomutVerildi(Button btn)
        {
            // Klasikte tıklanınca buton hemen turuncu olur.
            btn.SetResourceReference(Control.ForegroundProperty, "AccentText");
            btn.Tag = "Active";
        }

        // ---- Kapı butonları (bitler klasik MainPage ile aynı) ----

        private void btnSolAsagi_Click(object sender, RoutedEventArgs e) { KomutVerildi(btnSolAsagi); FirinKontrol.KapiKomut(2, 3); }
        private void btnSolYukari_Click(object sender, RoutedEventArgs e) { KomutVerildi(btnSolYukari); FirinKontrol.KapiKomut(3, 2); }
        private void btnSolAc_Click(object sender, RoutedEventArgs e) { KomutVerildi(btnSolAc); FirinKontrol.KapiKomut(1, 0); }
        private void btnSolKapat_Click(object sender, RoutedEventArgs e) { KomutVerildi(btnSolKapat); FirinKontrol.KapiKomut(0, 1); }
        private void btnSagAsagi_Click(object sender, RoutedEventArgs e) { KomutVerildi(btnSagAsagi); FirinKontrol.KapiKomut(6, 7); }
        private void btnSagYukari_Click(object sender, RoutedEventArgs e) { KomutVerildi(btnSagYukari); FirinKontrol.KapiKomut(7, 6); }
        private void btnSagAc_Click(object sender, RoutedEventArgs e) { KomutVerildi(btnSagAc); FirinKontrol.KapiKomut(5, 4); }
        private void btnSagKapat_Click(object sender, RoutedEventArgs e) { KomutVerildi(btnSagKapat); FirinKontrol.KapiKomut(4, 5); }

        // ---- Klepe ayar kutuları (klasik PreviewMouseDown ile aynı iş) ----

        private void btnDamper_Click(object sender, RoutedEventArgs e)
        {
            bool birinci = sender == btnDamper1;
            TextBlock txt = birinci ? txtDamper1 : txtDamper2;

            var num = new Numpad(txt.Text, 0, 100);
            if (num.ShowDialog() == true)
            {
                ushort deger = ushort.TryParse(num.GirilenMetin, out var val) ? val : (ushort)0;
                FirinKontrol.DamperYaz(birinci ? 1 : 2, deger);
                txt.Text = num.GirilenMetin;
            }
        }

        // ---- Reçete seçimi ----

        /// <summary>Listede aktif olandan başka reçete seçiliyse başlık yerine "KAYDET'e basın" uyarısı gösterilir.</summary>
        private void KaydetUyarisiGuncelle()
        {
            bool bekliyor = FirinKontrol.KayitBekliyor(comboBox.SelectedItem);
            txtReceteSec.Text = bekliyor ? Res.m_kaydetUyari : Res.recete_sec;
            txtReceteSec.SetResourceReference(TextBlock.ForegroundProperty, bekliyor ? "WarningColor" : "PrimaryText");
        }

        private void btnReceteSec_Click(object sender, RoutedEventArgs e)
        {
            // Klasik btnReceteSec_Click ile aynı iş.
            FirinKontrol.AktifReceteSec(comboBox.SelectedItem as Recete);
            CreateTrendCanvas();
            KaydetUyarisiGuncelle();
            Globals.comboIndex = comboBox.SelectedIndex;
            Globals.LiveDataList.Clear();
            Globals.lastRecordedTime = 0;
            try { File.Delete(Globals.LiveDataJsonPath); } catch { }
            DrawOldDataOnGraph(); // liste boşaldı: eski canlı eğri silinir
        }

        public void LoadRecipe()
        {
            if (!Directory.Exists(MainPage.RecipesFolder))
                return;

            var files = Directory.GetFiles(MainPage.RecipesFolder, "*.json")
                                 .OrderBy(f => f)
                                 .ToList();

            foreach (var file in files)
            {
                try
                {
                    string json = File.ReadAllText(file);
                    var recete = JsonSerializer.Deserialize<Recete>(json);

                    if (recete != null)
                        comboBox.Items.Add(recete);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"{Res.recete_okunurken_hata_olustu}:\n{ex.Message}");
                }
            }

            FirinKontrol.SayfaReceteSecimi(comboBox);
        }

        // ---- Grafik: klasik MainPage hesabı + eksen yazıları ----

        /// <summary>Bölen 0 veya geçersizse 1 kullanılır (tüm sıcaklıklar/süreler 0 iken).</summary>
        private static double Bolen(double deger) => deger > 0 ? deger : 1;

        public void CreateTrendCanvas()
        {
            trendGraph.Children.Clear();
            eksenCanvas.Children.Clear();

            if (Globals.seciliRecete == null || Globals.seciliRecete.Adimlar == null || Globals.seciliRecete.Adimlar.Count < 1)
                return;

            var adimlar = Globals.seciliRecete.Adimlar;
            double w = trendGraph.Width;
            double h = trendGraph.Height;

            double maxSicaklik = adimlar.Max(a => a.HedefSicaklik1);
            double maxSicaklik2 = adimlar.Max(a => a.HedefSicaklik2);
            double totalSure = adimlar.Sum(a => a.SureDakika);

            double xScale = w / Bolen(totalSure);
            double yScale = h / Bolen(maxSicaklik);
            double yScale2 = h / Bolen(maxSicaklik2);

            EksenCiz(Bolen(maxSicaklik), totalSure);

            // Adım sınır çizgileri (son adım hariç)
            double xAdimSonu = 0;
            for (int i = 0; i < adimlar.Count - 1; i++)
            {
                xAdimSonu += adimlar[i].SureDakika * xScale;
                var cizgi = new Line { X1 = xAdimSonu, Y1 = 0, X2 = xAdimSonu, Y2 = h, StrokeThickness = 1 };
                cizgi.SetResourceReference(Shape.StrokeProperty, "PanelBorder");
                trendGraph.Children.Add(cizgi);
            }

            // Reçete G1 eğrisi
            var polyline = YeniEgri("Recete1Color");
            polyline.StrokeThickness = 4; // G2 ile çakışınca G1 de görünsün
            double now = 0;
            polyline.Points.Add(new Point(0, h));
            foreach (var adim in adimlar)
            {
                now += adim.SureDakika * xScale;
                polyline.Points.Add(new Point(now, h - (adim.HedefSicaklik1 * yScale)));
            }

            // Reçete G2 eğrisi (klasikteki gibi kendi maksimumuna göre ölçeklenir)
            var polyline2 = YeniEgri("Recete2Color");
            double now2 = 0;
            polyline2.Points.Add(new Point(0, h));
            foreach (var adim in adimlar)
            {
                now2 += adim.SureDakika * xScale;
                polyline2.Points.Add(new Point(now2, h - (adim.HedefSicaklik2 * yScale2)));
            }

            polylineLiveTemp1.SetResourceReference(Shape.StrokeProperty, "Grup1Color");
            polylineLiveTemp1.StrokeThickness = 2;
            polylineLiveTemp1.StrokeLineJoin = PenLineJoin.Round;
            polylineLiveTemp2.SetResourceReference(Shape.StrokeProperty, "Grup2Color");
            polylineLiveTemp2.StrokeThickness = 2;
            polylineLiveTemp2.StrokeLineJoin = PenLineJoin.Round;

            trendGraph.Children.Add(polyline);
            trendGraph.Children.Add(polyline2);
            trendGraph.Children.Add(polylineLiveTemp1);
            trendGraph.Children.Add(polylineLiveTemp2);
        }

        private static Polyline YeniEgri(string renkAnahtari)
        {
            var p = new Polyline { StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round };
            p.SetResourceReference(Shape.StrokeProperty, renkAnahtari);
            return p;
        }

        /// <summary>°C ekseni (0, yarı, maksimum = Reçete G1 maksimumu) ve saat ekseni (H:MM).</summary>
        private void EksenCiz(double maxSicaklik, double toplamDakika)
        {
            double ox = Canvas.GetLeft(trendGraph);
            double oy = Canvas.GetTop(trendGraph);
            double w = trendGraph.Width;
            double h = trendGraph.Height;

            // Y ekseni: 3 seviye
            for (int i = 0; i <= 2; i++)
            {
                double deger = maxSicaklik * i / 2.0;
                double y = oy + h - h * i / 2.0;

                var izgara = new Line { X1 = ox, Y1 = y, X2 = ox + w, Y2 = y, StrokeThickness = 1 };
                izgara.SetResourceReference(Shape.StrokeProperty, "PanelBorder");
                eksenCanvas.Children.Add(izgara);

                var yazi = new TextBlock
                {
                    Text = Math.Round(deger).ToString(CultureInfo.InvariantCulture),
                    Width = ox - 8,
                    TextAlignment = TextAlignment.Right,
                    Style = (Style)FindResource("EksenYaziStyle")
                };
                Canvas.SetLeft(yazi, 0);
                Canvas.SetTop(yazi, y - 10);
                eksenCanvas.Children.Add(yazi);
            }

            // X ekseni: en fazla 6 aralık olacak şekilde uygun adım
            if (toplamDakika <= 0) return;
            int[] adaylar = { 10, 15, 30, 60, 120, 180, 240, 360, 480, 720, 1440, 2880 };
            int adim = adaylar.FirstOrDefault(a => toplamDakika / a <= 6);
            if (adim == 0) adim = (int)Math.Ceiling(toplamDakika / 6.0);

            for (int dk = 0; dk <= toplamDakika + 0.001; dk += adim)
            {
                double x = ox + dk * w / toplamDakika;
                var yazi = new TextBlock
                {
                    Text = $"{dk / 60}:{dk % 60:D2}",
                    Style = (Style)FindResource("EksenYaziStyle")
                };
                yazi.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                double sol = x - yazi.DesiredSize.Width / 2;
                sol = Math.Max(0, Math.Min(sol, eksenCanvas.Width - yazi.DesiredSize.Width));
                Canvas.SetLeft(yazi, sol);
                Canvas.SetTop(yazi, oy + h + 3);
                eksenCanvas.Children.Add(yazi);
            }
        }

        private void LiveTemp()
        {
            if (Globals.seciliRecete == null || Globals.seciliRecete.Adimlar == null || Globals.seciliRecete.Adimlar.Count == 0)
                return;

            if (Globals.LiveDataList.Count == 0) return;

            double totalSure = Globals.seciliRecete.Adimlar.Sum(a => a.SureDakika) * 60;
            double xScale = trendGraph.Width / Bolen(totalSure);
            double yScale = trendGraph.Height / Bolen(Globals.seciliRecete.Adimlar.Max(a => a.HedefSicaklik1));

            var last = Globals.LiveDataList.Last();
            double x = last.Time * xScale;
            if (x > trendGraph.Width) return;

            // Yeni reçete başladıysa (süre geri gittiyse) önceki çalışmanın eğrisi silinir; yoksa sondan başa çizgi çekilir.
            if (polylineLiveTemp1.Points.Count > 0 && x < polylineLiveTemp1.Points[^1].X - 0.5)
            {
                polylineLiveTemp1.Points.Clear();
                polylineLiveTemp2.Points.Clear();
            }

            polylineLiveTemp1.Points.Add(new Point(x, trendGraph.Height - (last.Tc1 * yScale)));
            polylineLiveTemp2.Points.Add(new Point(x, trendGraph.Height - (last.Tc2 * yScale)));
        }

        private void LoadLiveDataFromJson()
        {
            if (File.Exists(Globals.LiveDataJsonPath))
            {
                try
                {
                    string json = File.ReadAllText(Globals.LiveDataJsonPath);
                    var data = JsonSerializer.Deserialize<List<LiveDataPoint>>(json);
                    if (data != null)
                    {
                        Globals.LiveDataList = data;
                        Globals.lastRecordedTime = data.LastOrDefault()?.Time ?? 0;
                    }
                }
                catch { Globals.LiveDataList.Clear(); }
            }
        }

        private void DrawOldDataOnGraph()
        {
            if (Globals.seciliRecete == null || Globals.seciliRecete.Adimlar == null || Globals.seciliRecete.Adimlar.Count == 0)
                return;

            double totalSure = Globals.seciliRecete.Adimlar.Sum(a => a.SureDakika) * 60;
            double xScale = trendGraph.Width / Bolen(totalSure);
            double yScale = trendGraph.Height / Bolen(Globals.seciliRecete.Adimlar.Max(a => a.HedefSicaklik1));

            polylineLiveTemp1.Points.Clear();
            polylineLiveTemp2.Points.Clear();

            foreach (var data in Globals.LiveDataList)
            {
                double x = data.Time * xScale;
                if (x > trendGraph.Width) continue;

                polylineLiveTemp1.Points.Add(new Point(x, trendGraph.Height - (data.Tc1 * yScale)));
                polylineLiveTemp2.Points.Add(new Point(x, trendGraph.Height - (data.Tc2 * yScale)));
            }
        }
    }
}
