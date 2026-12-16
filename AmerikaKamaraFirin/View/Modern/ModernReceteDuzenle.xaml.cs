using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Path = System.IO.Path;

namespace AmerikaKamaraFirin.View.Modern
{
    /// <summary>
    /// Modern reçete düzenleme. Klasik ReceteDuzenle ile aynı işi yapar, adımların kopyası üzerinde çalışır.
    /// </summary>
    public partial class ModernReceteDuzenle : Window
    {
        private readonly string eskiAd;
        private readonly Recete kopya;

        public ModernReceteDuzenle(Recete recete)
        {
            InitializeComponent();

            string tema = MainPage.GetSetting("ModernAcik") == 1 ? "Acik" : "Koyu";
            Resources.MergedDictionaries[0] = new ResourceDictionary
            {
                Source = new Uri($"/AmerikaKamaraFirin;component/View/Modern/Temalar/{tema}.xaml", UriKind.Relative)
            };

            eskiAd = recete.Adi;
            kopya = new Recete
            {
                Adi = recete.Adi,
                Adimlar = recete.Adimlar.Select((a, i) => new Adim
                {
                    AdimNo = i + 1,
                    HedefSicaklik1 = a.HedefSicaklik1,
                    HedefSicaklik2 = a.HedefSicaklik2,
                    SureDakika = a.SureDakika,
                    BacaAciklik1 = a.BacaAciklik1,
                    BacaAciklik2 = a.BacaAciklik2
                }).ToList()
            };

            string grup1 = AmerikaKamaraFirin.Resources.G1degeri.Trim();
            string grup2 = AmerikaKamaraFirin.Resources.G2Degeri.Trim();
            string baca = AmerikaKamaraFirin.Resources.baca_aciklik.Trim();
            baslikGrup1.Text = grup1 + " (°C)";
            baslikGrup2.Text = grup2 + " (°C)";
            baslikBaca1.Text = baca + "\n" + grup1;
            baslikBaca2.Text = baca + "\n" + grup2;
            Resources["SilYazisi"] = AmerikaKamaraFirin.Resources.delete.Trim().ToUpper();
            btnEkle.Content = AmerikaKamaraFirin.Resources.add.Trim().ToUpper();
            kaydetYazi.Text = AmerikaKamaraFirin.Resources.kaydet.Trim().ToUpper();

            txtAd.Text = kopya.Adi;
            lstAdimlar.ItemsSource = kopya.Adimlar;
        }

        /// <summary>Klasik arayüzle aynı dosya adı ve JSON biçimi.</summary>
        public static void Kaydet(Recete recete)
        {
            Directory.CreateDirectory(MainPage.RecipesFolder);
            string yol = Path.Combine(MainPage.RecipesFolder, Globals.RemoveTurkishAndSpecialChars(recete.Adi) + ".json");
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };
            File.WriteAllText(yol, JsonSerializer.Serialize(recete, options));
        }

        // Sınırlar klasik ReceteDuzenle.Keyboard_GotFocus1 ile aynı.
        private static int UstSinir(string alan) => alan switch
        {
            "Sicaklik1" or "Sicaklik2" => 1600,
            "Sure" => 1200,
            _ => 100
        };

        private static string? DegerIste(Button buton)
        {
            var num = new Numpad(buton.Content?.ToString() ?? "", (string)buton.Tag == "Sure" ? 1 : 0, UstSinir((string)buton.Tag));
            return num.ShowDialog() == true ? num.GirilenMetin : null;
        }

        private void Deger_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { DataContext: Adim adim } buton) return;
            if (!int.TryParse(DegerIste(buton), out int deger)) return;

            switch ((string)buton.Tag)
            {
                case "Sicaklik1": adim.HedefSicaklik1 = deger; break;
                case "Sicaklik2": adim.HedefSicaklik2 = deger; break;
                case "Sure": adim.SureDakika = deger; break;
                case "Baca1": adim.BacaAciklik1 = deger; break;
                case "Baca2": adim.BacaAciklik2 = deger; break;
            }
            lstAdimlar.Items.Refresh();
        }

        private void Yeni_Click(object sender, RoutedEventArgs e)
        {
            var buton = (Button)sender;
            string? deger = DegerIste(buton);
            if (deger != null)
                buton.Content = deger;
        }

        private void Ad_Click(object sender, RoutedEventArgs e)
        {
            var key = new Keyboard(kopya.Adi);
            if (key.ShowDialog() == true)
            {
                kopya.Adi = key.GirilenMetin;
                txtAd.Text = kopya.Adi;
            }
        }

        private void SilAdim_Click(object sender, RoutedEventArgs e)
        {
            if (kopya.Adimlar.Count <= 1)
            {
                MessageBox.Show(AmerikaKamaraFirin.Resources.recetede_en_az_1_adim_olmalı);
                return;
            }

            if (sender is not Button { DataContext: Adim adim }) return;

            kopya.Adimlar.Remove(adim);
            for (int i = 0; i < kopya.Adimlar.Count; i++)
                kopya.Adimlar[i].AdimNo = i + 1;
            lstAdimlar.Items.Refresh();
        }

        private void EkleAdim_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(yeniSicaklik1.Content.ToString(), out int sicaklik1) &&
                int.TryParse(yeniSicaklik2.Content.ToString(), out int sicaklik2) &&
                int.TryParse(yeniSure.Content.ToString(), out int sure) && sure >= 1 &&
                int.TryParse(yeniBaca1.Content.ToString(), out int baca1) &&
                int.TryParse(yeniBaca2.Content.ToString(), out int baca2))
            {
                kopya.Adimlar.Add(new Adim
                {
                    AdimNo = kopya.Adimlar.Count + 1,
                    HedefSicaklik1 = sicaklik1,
                    HedefSicaklik2 = sicaklik2,
                    SureDakika = sure,
                    BacaAciklik1 = baca1,
                    BacaAciklik2 = baca2
                });
                lstAdimlar.Items.Refresh();

                // Klasikteki gibi sıcaklık ve süre boşaltılır, baca değerleri kalır.
                yeniSicaklik1.Content = "";
                yeniSicaklik2.Content = "";
                yeniSure.Content = "";
            }
            else
            {
                MessageBox.Show(AmerikaKamaraFirin.Resources.m_gecerliDeger);
            }
        }

        private void Kaydet_Click(object sender, RoutedEventArgs e)
        {
            if (kopya.Adimlar.Any(a => a.SureDakika < 1))
            {
                MessageBox.Show(AmerikaKamaraFirin.Resources.m_adimSuresiEnAz);
                return;
            }

            if (kopya.Adi != eskiAd)
            {
                // Reçete adı değiştiğinde eski dosyayı sil
                string eskiYol = Path.Combine(MainPage.RecipesFolder, Globals.RemoveTurkishAndSpecialChars(eskiAd) + ".json");
                if (File.Exists(eskiYol))
                    File.Delete(eskiYol);
            }

            Kaydet(kopya);
            MessageBox.Show(AmerikaKamaraFirin.Resources.recete_basariyla_kaydedildi);
            Close();
        }

        private void Kapat_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
