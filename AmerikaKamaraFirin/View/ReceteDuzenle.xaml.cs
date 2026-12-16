using System;
using System.Linq;
using System.IO;
using System.Linq.Expressions;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AmerikaKamaraFirin.View
{
    /// <summary>
    /// ReceteDuzenle.xaml etkileşim mantığı
    /// </summary>
    public partial class ReceteDuzenle : Window
    {
        private Recete _recete;
        public string eskirecete;
        public Recete recete;
        Keyboard key;
        Numpad num;

        public ReceteDuzenle(Recete recetes)
        {
            InitializeComponent();
            recete = recetes;
            eskirecete = recete.Adi;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (_recete.Adimlar.Any(a => a.SureDakika < 1))
            {
                MessageBox.Show(AmerikaKamaraFirin.Resources.m_adimSuresiEnAz);
                return;
            }

            _recete.Adi = txtReceteAdi.Text;

            if (_recete.Adi != eskirecete)
            {
                // Reçete adı değiştiğinde eski dosyayı sil
                string eskiDosyaAdi = Globals.RemoveTurkishAndSpecialChars(eskirecete);
                string eskiKlasor = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Recipes");
                string eskiYol = Path.Combine(eskiKlasor, eskiDosyaAdi + ".json");
                if (File.Exists(eskiYol))
                {
                    File.Delete(eskiYol);
                }
            }

            // Güvenli dosya adı oluştur
            string dosyaAdi = Globals.RemoveTurkishAndSpecialChars(_recete.Adi);
            string klasor = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Recipes");
            Directory.CreateDirectory(klasor);
            string yol = Path.Combine(klasor, dosyaAdi + ".json");

            // JSON serialize ve kaydet
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };

            File.WriteAllText(yol, JsonSerializer.Serialize(_recete, options));
            MessageBox.Show(AmerikaKamaraFirin.Resources.recete_basariyla_kaydedildi);
            Recipe.StaticWrapPanelInstance.Children.Clear(); // Reçeteleri yeniden yükle
            Recipe.LoadRecipes();
            this.Close();
        }
        private void SilAdim_Click(object sender, RoutedEventArgs e)
        {
            // Eğer sadece 1 adım kaldıysa, silinmesine izin verme
            if (_recete.Adimlar.Count <= 1)
            {
                MessageBox.Show(AmerikaKamaraFirin.Resources.recetede_en_az_1_adim_olmalı);
                return;
            }

            // Hangi butona tıklandığını al
            var button = sender as Button;
            if (button == null) return;

            // Bu butonun ait olduğu ListViewItem'ı bul
            var dataContext = button.DataContext as Adim;
            if (dataContext == null) return;

            // İlgili adımı listeden çıkar
            _recete.Adimlar.Remove(dataContext);

            // Adım numaralarını yeniden düzenle
            for (int i = 0; i < _recete.Adimlar.Count; i++)
                _recete.Adimlar[i].AdimNo = i + 1;

            // ListView'ı güncelle
            lstAdimlar.ItemsSource = null;
            lstAdimlar.ItemsSource = _recete.Adimlar;
        }
        private void EkleAdim_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtYeniSicaklik1.Text, out int sicaklik1) &&
                int.TryParse(txtYeniSicaklik2.Text, out int sicaklik2) &&
                int.TryParse(txtYeniSure.Text, out int sure) && sure >= 1 &&
                int.TryParse(txtYeniBaca1.Text, out int baca1) &&
                int.TryParse(txtYeniBaca2.Text, out int baca2))
            {
                // Yeni adım nesnesi oluştur
                var yeniAdim = new Adim
                {
                    AdimNo = _recete.Adimlar.Count + 1,
                    HedefSicaklik1 = sicaklik1,
                    HedefSicaklik2 = sicaklik2,
                    SureDakika = sure,
                    BacaAciklik1 = baca1,
                    BacaAciklik2 = baca2
                };

                // Listeye ekle
                _recete.Adimlar.Add(yeniAdim);

                // ListView'i güncelle
                lstAdimlar.ItemsSource = null;
                lstAdimlar.ItemsSource = _recete.Adimlar;

                // Giriş kutularını temizle
                txtYeniSicaklik1.Text = "";
                txtYeniSicaklik2.Text = "";
                txtYeniSure.Text = "";
            }
            else
            {
                MessageBox.Show(AmerikaKamaraFirin.Resources.m_gecerliDeger);
            }
        }
        private void Close_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }


        private void Keyboard_GotFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox txb)
            {
                key = new Keyboard(txb.Text);
                if (key.ShowDialog() == true)
                {
                    txb.Text = key.GirilenMetin;
                }
            }
        }

        private void Keyboard_GotFocus1(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox txb)
            {
                int maxx = 1000;
                if(txb.Name == "txtYeniSicaklik1") maxx = 1600;
                else if(txb.Name == "txtYeniSicaklik2") maxx = 1600;
                else if(txb.Name == "txtYeniSure") maxx = 1200;
                else if(txb.Name == "txtYeniBaca1") maxx = 100;
                else if(txb.Name == "txtYeniBaca2") maxx = 100;
                else if(txb.Name == "hedefTemp1") maxx = 1600;
                else if(txb.Name == "hedefTemp2") maxx = 1600;
                else if(txb.Name == "hedefSure") maxx = 1200;
                else if(txb.Name == "hedefBaca1") maxx = 100;
                else if(txb.Name == "hedefBaca2") maxx = 100;


                int minn = txb.Name is "txtYeniSure" or "hedefSure" ? 1 : 0;
                num = new Numpad(txb.Text, minn, maxx);
                if (num.ShowDialog() == true)
                {
                    txb.Text = num.GirilenMetin;
                }
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            for (int i = 0; i < recete.Adimlar.Count; i++)
                recete.Adimlar[i].AdimNo = i + 1;
            _recete = recete;
            txtReceteAdi.Text = recete.Adi;
            lstAdimlar.ItemsSource = _recete.Adimlar;
        }
    }
}
