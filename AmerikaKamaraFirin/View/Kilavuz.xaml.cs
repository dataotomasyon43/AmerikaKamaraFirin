using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace AmerikaKamaraFirin.View
{
    /// <summary>
    /// Kullanım kılavuzu. Metin Kilavuz/manual.{en|tr}.txt dosyasındadır:
    /// "= " bölüm, "## " alt başlık, "- " madde, "! " uyarı, "[ad]" ekran görüntüsü, diğer satırlar paragraf.
    /// </summary>
    public partial class Kilavuz : Window
    {
        private readonly List<(string Baslik, List<string> Satirlar)> liste = new();
        private readonly DispatcherTimer alarmTakibi = new() { Interval = TimeSpan.FromMilliseconds(500) };
        private readonly string dil = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" ? "tr" : "en";

        public Kilavuz()
        {
            InitializeComponent();
            TusTakimiTemasi.Uygula(this);
            if (!App.GelistirmeKlasoru) WindowState = WindowState.Maximized;

            Oku();
            for (int i = 0; i < liste.Count; i++)
            {
                int no = i;
                var buton = new Button
                {
                    Content = liste[i].Baslik, Height = 50, Margin = new Thickness(0, 0, 0, 6), FontSize = 18,
                    Style = (Style)FindResource("TusStyle")
                };
                buton.Click += (s, e) => Goster(no);
                bolumler.Children.Add(buton);
            }
            Goster(0);

            // Kılavuz alarm çubuğunu örttüğü için siren başlayınca kapanır.
            bool sirenVardi = Plc.r_siren;
            alarmTakibi.Tick += (s, e) =>
            {
                if (Plc.r_siren && !sirenVardi) Close();
                sirenVardi = Plc.r_siren;
            };
            alarmTakibi.Start();
            Closed += (s, e) => alarmTakibi.Stop();
        }

        private void Oku()
        {
            var kaynak = Application.GetResourceStream(new Uri($"/AmerikaKamaraFirin;component/Kilavuz/manual.{dil}.txt", UriKind.Relative));
            using var okuyucu = new StreamReader(kaynak.Stream);
            while (okuyucu.ReadLine() is { } satir)
            {
                if (satir.StartsWith("= ")) liste.Add((satir[2..], new List<string>()));
                else if (liste.Count > 0 && satir.Length > 0) liste[^1].Satirlar.Add(satir);
            }
        }

        private void Goster(int no)
        {
            for (int i = 0; i < bolumler.Children.Count; i++)
                ((Button)bolumler.Children[i]).SetResourceReference(Control.BorderBrushProperty, i == no ? "Tus.Tamam" : "Tus.TusCerceve");

            icerik.Children.Clear();
            Ekle(Yazi(liste[no].Baslik, 28, FontWeights.Bold), 0, 8);

            foreach (var satir in liste[no].Satirlar)
            {
                if (satir.StartsWith("## ")) Ekle(Yazi(satir[3..], 21, FontWeights.Bold), 14, 4);
                else if (satir.StartsWith("- ")) Ekle(Madde("•", satir[2..], "Tus.Yazi"), 3, 3);
                else if (satir.StartsWith("! ")) Ekle(Uyari(satir[2..]), 5, 5);
                else if (satir.StartsWith('[') && satir.EndsWith(']')) Resim(satir[1..^1]);
                else Ekle(Yazi(satir, 18, FontWeights.Normal), 3, 6);
            }
            kaydirma.ScrollToTop();
        }

        private void Ekle(FrameworkElement oge, double ust, double alt)
        {
            oge.Margin = new Thickness(0, ust, 0, alt);
            icerik.Children.Add(oge);
        }

        private static TextBlock Yazi(string metin, double boyut, FontWeight agirlik, string renk = "Tus.Yazi")
        {
            var yazi = new TextBlock { Text = metin, FontSize = boyut, FontWeight = agirlik, TextWrapping = TextWrapping.Wrap };
            yazi.SetResourceReference(TextBlock.ForegroundProperty, renk);
            return yazi;
        }

        private static DockPanel Madde(string simge, string metin, string renk)
        {
            var satir = new DockPanel();
            // "1. ..." biçimindeki maddeler numaralıdır, ayrıca nokta konmaz.
            if (!(metin.Length > 2 && char.IsDigit(metin[0]) && metin[1] == '.'))
            {
                var isaret = Yazi(simge, 18, FontWeights.Bold, renk);
                isaret.Width = 28;
                satir.Children.Add(isaret);
            }
            satir.Children.Add(Yazi(metin, 18, FontWeights.Normal));
            return satir;
        }

        private static Border Uyari(string metin)
        {
            var kutu = new Border { BorderThickness = new Thickness(5, 0, 0, 0), Padding = new Thickness(10, 6, 6, 6), Child = Madde("⚠", metin, "Tus.Sil") };
            kutu.SetResourceReference(Border.BorderBrushProperty, "Tus.Sil");
            return kutu;
        }

        /// <summary>Seçili temanın ve dilin ekran görüntüsü; o temada yoksa atlanır.</summary>
        private void Resim(string ad)
        {
            string tema = TemaServisi.Secili == TemaServisi.Modern ? "modern" : "klasik";
            try
            {
                var resim = new BitmapImage(new Uri($"pack://application:,,,/AmerikaKamaraFirin;component/Kilavuz/img/{dil}/{tema}-{ad}.jpg"));
                Ekle(new Image { Source = resim, MaxWidth = 640, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left }, 6, 12);
            }
            catch (IOException) { }
        }

        private void Kapat_Click(object sender, RoutedEventArgs e) => Close();
    }
}
