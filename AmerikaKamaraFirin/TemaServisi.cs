using AmerikaKamaraFirin.View;
using System.Windows;

namespace AmerikaKamaraFirin
{
    /// <summary>
    /// Klasik / Modern tema seçimi. Klasik ve modern Ayarlar sayfaları ortak kullanır.
    /// </summary>
    internal static class TemaServisi
    {
        public const int Klasik = 0;
        public const int Modern = 1;

        public static int Secili => MainPage.GetSetting("Tema") == Modern ? Modern : Klasik;

        /// <summary>Fırın çalışıyorken veya duraklatılmışken tema değiştirilemez.</summary>
        public static bool Kilitli => Plc.r_firinDurum || Plc.r_total_elapsed_time > 0;

        /// <summary>Temayı kaydedip programı yeniden başlatır.</summary>
        public static void Degistir(int tema)
        {
            if (Kilitli || Secili == tema) return;

            MainPage.SetSetting("Tema", tema);
            if (Secili != tema) return; // ayar kaydedilemedi

            YenidenBaslat();
        }

        /// <summary>Dil değişimindeki yöntemle aynı.</summary>
        public static void YenidenBaslat()
        {
            var exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
            System.Diagnostics.Process.Start(exePath);
            Application.Current.Shutdown();
        }
    }
}
