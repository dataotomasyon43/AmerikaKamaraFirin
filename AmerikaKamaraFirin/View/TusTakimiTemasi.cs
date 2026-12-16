using System.Windows;

namespace AmerikaKamaraFirin.View
{
    /// <summary>Modern tema seçiliyse klavye/numpad renklerini modern paletten alır.</summary>
    internal static class TusTakimiTemasi
    {
        public static void Uygula(Window pencere)
        {
            if (TemaServisi.Secili != TemaServisi.Modern) return;

            string ad = MainPage.GetSetting("ModernAcik") == 1 ? "Acik" : "Koyu";
            var tema = new ResourceDictionary
            {
                Source = new Uri($"/AmerikaKamaraFirin;component/View/Modern/Temalar/{ad}.xaml", UriKind.Relative)
            };

            foreach (var (tus, modern) in new[]
            {
                ("Tus.Zemin", "AppBackground"), ("Tus.Cerceve", "AccentColor"), ("Tus.Tus", "CardBackground"),
                ("Tus.TusCerceve", "PanelBorder"), ("Tus.Yazi", "PrimaryText"), ("Tus.AlanZemin", "CardBackground"),
                ("Tus.AlanYazi", "PrimaryText"), ("Tus.Tamam", "OkColor"), ("Tus.Sil", "ErrorColor")
            })
                pencere.Resources[tus] = tema[modern];
        }
    }
}
