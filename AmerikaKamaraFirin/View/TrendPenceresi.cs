using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace AmerikaKamaraFirin.View
{
    /// <summary>
    /// Geçmiş bir çalışmanın trendi (Kayıtlar sayfasında satıra dokununca). Klasik ve modern temada aynı koyu görünüm.
    /// Ölçülen sıcaklıklar (Grup 1/2) ve o günkü reçetenin hedef rampası çizilir; duraklamalar kesikli dikey çizgidir.
    /// </summary>
    internal class TrendPenceresi : Window
    {
        private static readonly Brush Arka = Renk("#181B20"), Kart = Renk("#272D35"), Cizgi = Renk("#3A424D"),
            Yazi = Renk("#E8EAED"), Soluk = Renk("#9AA3AE"), Recete1 = Renk("#5CC872"), Grup1 = Renk("#FFE04D"),
            Recete2 = Renk("#4DA3FF"), Grup2 = Renk("#F79A40"), Uyari = Renk("#FFB347");

        private const double GrafikG = 860, GrafikY = 420, SolBosluk = 56, AltBosluk = 30;

        public static void Ac(DependencyObject kaynak, SureTakip.CalismaKaydi kayit)
        {
            var veri = SureTakip.TrendOku(kayit.TrendYolu);
            if (veri == null)
            {
                new Message(AmerikaKamaraFirin.Resources.kayit_trendYok).Show();
                return;
            }
            var p = new TrendPenceresi(kayit, veri) { Owner = GetWindow(kaynak) };
            p.ShowDialog();
        }

        private TrendPenceresi(SureTakip.CalismaKaydi kayit, SureTakip.TrendKaydi veri)
        {
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            SizeToContent = SizeToContent.WidthAndHeight;
            Background = Arka;
            FontFamily = new FontFamily("Segoe UI");

            var kok = new Border { BorderBrush = Cizgi, BorderThickness = new Thickness(1), Padding = new Thickness(18), Background = Kart };
            var yigin = new StackPanel();
            kok.Child = yigin;
            Content = kok;

            // Başlık: reçete, tarih ve saatler, sonuç, kapat
            var baslik = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            var kapat = new Button
            {
                Content = "✕", Width = 56, Height = 48, FontSize = 22, Foreground = Yazi, Background = Arka,
                BorderBrush = Cizgi, Cursor = System.Windows.Input.Cursors.Hand,
            };
            kapat.Click += (_, _) => Close();
            DockPanel.SetDock(kapat, Dock.Right);
            baslik.Children.Add(kapat);
            var bilgi = new StackPanel();
            bilgi.Children.Add(new TextBlock { Text = kayit.Recete, FontSize = 22, FontWeight = FontWeights.Bold, Foreground = Yazi });
            var alt = new TextBlock { FontSize = 15, Foreground = Soluk, Margin = new Thickness(0, 2, 0, 0) };
            alt.Inlines.Add($"{kayit.Tarih}   {kayit.Saatler}   {AmerikaKamaraFirin.Resources.sure_adim} {kayit.Adim}   {AmerikaKamaraFirin.Resources.kayit_calisma} {kayit.Calisma}   ");
            alt.Inlines.Add(new System.Windows.Documents.Run(kayit.Sonuc) { FontWeight = FontWeights.Bold, Foreground = kayit.Tamamlandi ? Recete1 : Uyari });
            bilgi.Children.Add(alt);
            baslik.Children.Add(bilgi);
            yigin.Children.Add(baslik);

            yigin.Children.Add(Grafik(veri));

            // Açıklama
            var aciklama = new WrapPanel { Margin = new Thickness(SolBosluk, 10, 0, 0) };
            void A(Brush renk, string metin, bool kesikli)
            {
                aciklama.Children.Add(new Line { X1 = 0, X2 = 26, Y1 = 9, Y2 = 9, Stroke = renk, StrokeThickness = 3, StrokeDashArray = kesikli ? new DoubleCollection { 2, 1.5 } : null, Margin = new Thickness(0, 0, 6, 0) });
                aciklama.Children.Add(new TextBlock { Text = metin, Foreground = Soluk, FontSize = 14, Margin = new Thickness(0, 0, 22, 0) });
            }
            A(Recete1, AmerikaKamaraFirin.Resources.receteDegeri + " G1", true);
            A(Grup1, AmerikaKamaraFirin.Resources.G1degeri, false);
            A(Recete2, AmerikaKamaraFirin.Resources.receteDegeri + " G2", true);
            A(Grup2, AmerikaKamaraFirin.Resources.G2Degeri, false);
            if (veri.Duraklamalar?.Count > 0) A(Uyari, AmerikaKamaraFirin.Resources.sure_duraklama, true);
            yigin.Children.Add(aciklama);
        }

        private static Canvas Grafik(SureTakip.TrendKaydi veri)
        {
            var c = new Canvas { Width = GrafikG, Height = GrafikY, Background = Arka, ClipToBounds = true };
            double cizG = GrafikG - SolBosluk - 14, cizY = GrafikY - AltBosluk - 12;

            var adimlar = veri.Recete?.Adimlar ?? new List<Adim>();
            var noktalar = veri.Noktalar ?? new List<LiveDataPoint>();
            double receteSure = adimlar.Sum(a => a.SureDakika * 60.0);
            double xMax = Math.Max(Math.Max(receteSure, noktalar.Count > 0 ? noktalar.Max(n => n.Time) : 0), 60);
            double yVeri = Math.Max(adimlar.Count > 0 ? adimlar.Max(a => Math.Max(a.HedefSicaklik1, a.HedefSicaklik2)) : 0,
                                    noktalar.Count > 0 ? noktalar.Max(n => Math.Max(n.Tc1, n.Tc2)) : 0);
            double adimY = YuvarlakAdim(Math.Max(yVeri, 50) / 4);
            double yMax = Math.Ceiling(Math.Max(yVeri, 50) * 1.05 / adimY) * adimY;

            double X(double t) => SolBosluk + t / xMax * cizG;
            double Y(double v) => 12 + cizY - v / yMax * cizY;

            // Izgara ve eksen yazıları
            for (double v = 0; v <= yMax + 0.1; v += adimY)
            {
                c.Children.Add(new Line { X1 = SolBosluk, X2 = SolBosluk + cizG, Y1 = Y(v), Y2 = Y(v), Stroke = Cizgi, StrokeThickness = 1 });
                Yaz(c, v.ToString("0", CultureInfo.InvariantCulture), SolBosluk - 8, Y(v), sagaYasla: true);
            }
            double adimX = YuvarlakZaman(xMax / 6);
            for (double t = 0; t <= xMax + 1; t += adimX)
            {
                c.Children.Add(new Line { X1 = X(t), X2 = X(t), Y1 = 12, Y2 = 12 + cizY, Stroke = Cizgi, StrokeThickness = 1 });
                Yaz(c, $"{(int)(t / 3600)}:{(int)(t / 60 % 60):D2}", X(t), 12 + cizY + 14, ortala: true);
            }

            // Hedef rampası (PLC gibi: adım başındaki değerden adım hedefine doğrusal)
            if (adimlar.Count > 0)
            {
                double bas1 = noktalar.Count > 0 ? noktalar[0].Tc1 : 25, bas2 = noktalar.Count > 0 ? noktalar[0].Tc2 : 25;
                var h1 = new Polyline { Stroke = Recete1, StrokeThickness = 2, StrokeDashArray = new DoubleCollection { 3, 2 } };
                var h2 = new Polyline { Stroke = Recete2, StrokeThickness = 2, StrokeDashArray = new DoubleCollection { 3, 2 } };
                double t = 0;
                h1.Points.Add(new Point(X(0), Y(bas1)));
                h2.Points.Add(new Point(X(0), Y(bas2)));
                foreach (var a in adimlar)
                {
                    t += a.SureDakika * 60.0;
                    h1.Points.Add(new Point(X(t), Y(a.HedefSicaklik1)));
                    h2.Points.Add(new Point(X(t), Y(a.HedefSicaklik2)));
                }
                c.Children.Add(h1);
                c.Children.Add(h2);
            }

            // Duraklamalar: reçete süresi duraklamada ilerlemediği için anlık dikey çizgi
            foreach (int d in veri.Duraklamalar ?? new List<int>())
                c.Children.Add(new Line { X1 = X(d), X2 = X(d), Y1 = 12, Y2 = 12 + cizY, Stroke = Uyari, StrokeThickness = 2, StrokeDashArray = new DoubleCollection { 4, 3 } });

            // Ölçülen
            var o1 = new Polyline { Stroke = Grup1, StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round };
            var o2 = new Polyline { Stroke = Grup2, StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round };
            foreach (var n in noktalar)
            {
                o1.Points.Add(new Point(X(n.Time), Y(n.Tc1)));
                o2.Points.Add(new Point(X(n.Time), Y(n.Tc2)));
            }
            c.Children.Add(o1);
            c.Children.Add(o2);

            if (noktalar.Count == 0)
                Yaz(c, AmerikaKamaraFirin.Resources.kayit_trendYok, GrafikG / 2, GrafikY / 2, ortala: true);
            return c;
        }

        private static void Yaz(Canvas c, string metin, double x, double y, bool sagaYasla = false, bool ortala = false)
        {
            var t = new TextBlock { Text = metin, Foreground = Soluk, FontSize = 13 };
            t.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(t, sagaYasla ? x - t.DesiredSize.Width : ortala ? x - t.DesiredSize.Width / 2 : x);
            Canvas.SetTop(t, y - t.DesiredSize.Height / 2);
            c.Children.Add(t);
        }

        private static double YuvarlakAdim(double ham)
        {
            foreach (double a in new double[] { 10, 20, 25, 50, 100, 200, 250, 500 })
                if (a >= ham) return a;
            return 1000;
        }

        private static double YuvarlakZaman(double hamSn)
        {
            foreach (double dk in new double[] { 5, 10, 15, 30, 60, 120, 180, 240, 360 })
                if (dk * 60 >= hamSn) return dk * 60;
            return 720 * 60;
        }

        private static Brush Renk(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }
    }
}
