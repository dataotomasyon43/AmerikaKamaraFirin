using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.IO.Path;

namespace AmerikaKamaraFirin.View.Modern
{
    /// <summary>
    /// Modern reçete listesi. Dosya adı, JSON biçimi, silme ve yeni reçete davranışı klasik Recipe ile aynıdır.
    /// </summary>
    public partial class ModernRecipe : Page
    {
        private const double KartGenisligi = 314;
        private const double KartYuksekligi = 184;

        public ModernRecipe()
        {
            InitializeComponent();
            Yukle();
        }

        private void Yukle()
        {
            kartlar.Children.Clear();
            if (!Directory.Exists(MainPage.RecipesFolder))
                return;

            kartlar.Children.Add(YeniReceteKarti());

            foreach (var dosya in Directory.GetFiles(MainPage.RecipesFolder, "*.json").OrderBy(f => f))
            {
                try
                {
                    var recete = JsonSerializer.Deserialize<Recete>(File.ReadAllText(dosya));
                    if (recete != null)
                        kartlar.Children.Add(ReceteKarti(recete));
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"{AmerikaKamaraFirin.Resources.recete_okunurken_hata_olustu}:\n{ex.Message}");
                }
            }
        }

        private static TextBlock Yazi(string metin, double boyut, string renk)
        {
            var yazi = new TextBlock { Text = metin, FontSize = boyut, FontWeight = FontWeights.Bold };
            yazi.SetResourceReference(TextBlock.ForegroundProperty, renk);
            return yazi;
        }

        private UIElement YeniReceteKarti()
        {
            var cerceve = new Rectangle
            {
                RadiusX = 8,
                RadiusY = 8,
                StrokeThickness = 2,
                StrokeDashArray = new DoubleCollection { 4, 3 },
                Fill = Brushes.Transparent
            };
            cerceve.SetResourceReference(Shape.StrokeProperty, "AccentColor");

            var icerik = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
            var arti = Yazi("+", 48, "AccentText");
            arti.HorizontalAlignment = HorizontalAlignment.Center;
            icerik.Children.Add(arti);
            icerik.Children.Add(Yazi(AmerikaKamaraFirin.Resources.new_recipe.Trim(), 20, "AccentText"));

            var kart = new Grid { Width = KartGenisligi, Height = KartYuksekligi, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Left, Cursor = Cursors.Hand };
            kart.Children.Add(cerceve);
            kart.Children.Add(icerik);
            kart.MouseLeftButtonUp += (s, e) => ReceteEkle();
            return kart;
        }

        private UIElement ReceteKarti(Recete recete)
        {
            var grid = new Grid { Margin = new Thickness(12, 10, 12, 10) };
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
            grid.RowDefinitions.Add(new RowDefinition());
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var ust = new DockPanel();
            var sil = new Button
            {
                Width = 76,
                Height = 48,
                Content = AmerikaKamaraFirin.Resources.delete.Trim().ToUpper(),
                Style = (Style)FindResource("OutlineButtonStyle")
            };
            sil.SetResourceReference(ForegroundProperty, "ErrorColor");
            sil.Click += (s, e) =>
            {
                if (MessageBox.Show($"'{recete.Adi}' {AmerikaKamaraFirin.Resources.recete_silinecek_onay}", AmerikaKamaraFirin.Resources.confirm_deletion, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                    ReceteSil(recete);
                e.Handled = true;
            };
            ust.Children.Add(sil);

            var ad = Yazi(recete.Adi, 20, "PrimaryText");
            ad.Margin = new Thickness(12, 0, 0, 0);
            ad.VerticalAlignment = VerticalAlignment.Center;
            ad.TextTrimming = TextTrimming.CharacterEllipsis;
            ust.Children.Add(ad);
            grid.Children.Add(ust);

            var grafik = Egriler(recete);
            Grid.SetRow(grafik, 1);
            grid.Children.Add(grafik);

            int toplam = recete.Adimlar.Sum(a => a.SureDakika);
            var sure = Yazi(AmerikaKamaraFirin.Resources.toplam_süre.Trim() + " ", 16, "SecondaryText");
            sure.FontWeight = FontWeights.Normal;
            sure.HorizontalAlignment = HorizontalAlignment.Right;
            var deger = new Run($"{toplam / 60}:{toplam % 60:D2}") { FontWeight = FontWeights.Bold };
            deger.SetResourceReference(TextElement.ForegroundProperty, "PrimaryText");
            sure.Inlines.Add(deger);
            Grid.SetRow(sure, 2);
            grid.Children.Add(sure);

            var kart = new Border
            {
                Width = KartGenisligi,
                Height = KartYuksekligi,
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Left,
                Cursor = Cursors.Hand,
                Style = (Style)FindResource("CardStyle"),
                Child = grid
            };
            kart.MouseLeftButtonUp += (s, e) => Duzenle(recete);
            return kart;
        }

        private static Canvas Egriler(Recete recete)
        {
            var canvas = new Canvas { Width = 286, Height = 76, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
            if (recete.Adimlar.Count < 2)
                return canvas;

            // Üst üste binerse ikisi de görünsün diye G1 kalın, G2 ince çizilir.
            Egri(canvas, recete.Adimlar, a => a.HedefSicaklik1, "Recete1Color", 4);
            Egri(canvas, recete.Adimlar, a => a.HedefSicaklik2, "Recete2Color", 2);
            return canvas;
        }

        private static void Egri(Canvas canvas, List<Adim> adimlar, Func<Adim, int> sicaklik, string renk, double kalinlik)
        {
            double toplamSure = adimlar.Sum(a => a.SureDakika);
            double enYuksek = adimlar.Max(sicaklik);
            if (toplamSure <= 0 || enYuksek <= 0)
                return;

            var cizgi = new Polyline { StrokeThickness = kalinlik, StrokeLineJoin = PenLineJoin.Round };
            cizgi.SetResourceReference(Shape.StrokeProperty, renk);
            cizgi.Points.Add(new Point(0, canvas.Height));

            double gecen = 0;
            foreach (var adim in adimlar)
            {
                gecen += adim.SureDakika;
                cizgi.Points.Add(new Point(gecen * canvas.Width / toplamSure, canvas.Height - sicaklik(adim) * canvas.Height / enYuksek));
            }
            canvas.Children.Add(cizgi);
        }

        private void Duzenle(Recete recete)
        {
            new ModernReceteDuzenle(recete) { Owner = Window.GetWindow(this) }.ShowDialog();
            Yukle();
        }

        private void ReceteEkle()
        {
            int adet = Directory.GetFiles(MainPage.RecipesFolder, "*.json").Length;
            var recete = new Recete { Adi = AmerikaKamaraFirin.Resources.new_recipe + " - " + adet };

            var rnd = new Random();
            for (int i = 0; i < 5; i++)
            {
                recete.Adimlar.Add(new Adim
                {
                    AdimNo = i + 1,
                    HedefSicaklik1 = rnd.Next(100, 300),
                    HedefSicaklik2 = rnd.Next(100, 300),
                    SureDakika = rnd.Next(10, 60),
                    BacaAciklik1 = rnd.Next(0, 100),
                    BacaAciklik2 = rnd.Next(0, 100)
                });
            }

            ModernReceteDuzenle.Kaydet(recete);
            MessageBox.Show(AmerikaKamaraFirin.Resources.recete_basariyla_kaydedildi);
            Yukle();
            Duzenle(recete);
        }

        private void ReceteSil(Recete recete)
        {
            string yol = Path.Combine(MainPage.RecipesFolder, Globals.RemoveTurkishAndSpecialChars(recete.Adi) + ".json");
            if (File.Exists(yol))
            {
                File.Delete(yol);
                MessageBox.Show(AmerikaKamaraFirin.Resources.recete_basariyla_silindi);
                Yukle();
            }
            else
            {
                MessageBox.Show(AmerikaKamaraFirin.Resources.recete_bulunamadi);
            }
        }
    }
}
