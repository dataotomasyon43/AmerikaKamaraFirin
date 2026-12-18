using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using AmerikaKamaraFirin;
using AmerikaKamaraFirin.View;

namespace MYG.Screenshots;

/// <summary>
/// Kullanım kılavuzu resimleri: AmerikaKamaraFirin.Screenshots.exe --kilavuz &lt;AmerikaKamaraFirin\Kilavuz\img&gt; tr-TR|en-US
/// (tools\kilavuz-resimleri.ps1 iki dili de çeker). Modern ve klasik temada çalışan ana sayfa (süre panosu + duraklama satırı),
/// Kayıtlar sayfası ve trend penceresi; 1024x768 JPG: img\{tr,en}\{modern,klasik}-{pano,kayitlar,trend}.jpg.
/// Siemens PLC'ye BAĞLANILMAZ: PLC döngüsü hiç başlamaz (bkz. Program), plcyazokundu false kaldığı için yazma dalları çalışmaz.
/// Süre panosunun durumu SureTakip'e reflection ile, geçmiş çalışmalar Canli.OrnekKayitlar ile aracın kendi klasörüne kurulur.
/// </summary>
internal static class Kilavuz
{
    private static readonly Assembly Uygulama = typeof(App).Assembly;
    private static readonly Type SureTakip = Uygulama.GetType("AmerikaKamaraFirin.SureTakip")!;
    private static string BaseDir => AppDomain.CurrentDomain.BaseDirectory;

    public static void Cek(string imgKlasoru)
    {
        string dil = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" ? "tr" : "en";
        string klasor = Path.Combine(imgKlasoru, dil);

        Canli.OrnekKayitlar();  // Kayıtlar sayfası ve trendler için uydurma geçmiş çalışmalar
        Demo.FillPlcValues();   // 3. adımda, 2 saattir ısıtan fırın
        Globals.seciliRecete = Demo.FirstRecipe;
        Program.SetPlc("plcokundu", true); // ana sayfa canlı trendi buna bakar (Canli ile aynı)
        SureDurumuKur();

        foreach (bool modern in new[] { true, false })
        {
            string tema = modern ? "modern" : "klasik";
            var host = Ac(modern, "btnMainPage", null);
            Shot.SaveJpg(host, Path.Combine(klasor, $"{tema}-pano.jpg"));
            host.Close();

            host = Ac(modern, "btnKayitlar", modern ? null : new Kayitlar());
            Shot.SaveJpg(host, Path.Combine(klasor, $"{tema}-kayitlar.jpg"));
            TrendBindir(host);
            Shot.SaveJpg(host, Path.Combine(klasor, $"{tema}-trend.jpg"));
            host.Close();
        }
        Temizle();
    }

    private static Window Ac(bool modern, string sayfa, Page klasikSayfa)
    {
        Window host, pencere;
        if (modern)
        {
            host = Program.OpenModern(sayfa == "btnMainPage" ? null : sayfa, out var w);
            pencere = w;
        }
        else
        {
            var w = Program.NewWindow(sayfa);
            host = Shot.Adopt(w, 1024, 768);
            ((Frame)w.FindName("Pages")).Navigate(klasikSayfa ?? new MainPage());
            Shot.Pump(1200);
            pencere = w;
        }
        Program.Invoke(pencere, "UItimerTick", null, EventArgs.Empty); // üst çubuk tarih/saat, alarm çubuğu
        var icerik = ((Frame)pencere.FindName("Pages")).Content;
        icerik?.GetType().GetMethod("TimerAction")?.Invoke(icerik, null); // süre panosu / kayıt listesi
        Shot.Pump(300);
        return host;
    }

    /// <summary>Süre panosu: 2 saat ısıtma, 1 kez 7 dk duraklatılmış, şimdi 3. adımda çalışıyor.</summary>
    private static void SureDurumuKur()
    {
        var simdi = DateTime.Now;
        var baslama = simdi.AddSeconds(-(7200 + 420));
        var json = JsonSerializer.Serialize(new
        {
            ReceteBaslama = baslama, ReceteAdi = Demo.FirstRecipe.Adi, AdimSayisi = Demo.FirstRecipe.Adimlar.Count,
            Adim = 2, AdimBaslama = simdi.AddSeconds(-2400),
            SonDuraklamaBaslama = baslama.AddSeconds(3800), ToplamDuraklamaSn = 420, DuraklamaSayisi = 1,
            SonToplam = 7200, SonAdim = 2, MaxTc1 = 214, MaxTc2 = 209, DuraklamaNoktalari = new[] { 3800 },
        });
        var tip = SureTakip.GetNestedType("Durum", BindingFlags.NonPublic)!;
        SureTakip.GetField("durum", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, JsonSerializer.Deserialize(json, tip));
    }

    /// <summary>Trend penceresi modaldır: içeriği Kayıtlar sayfasının ortasına bindirilip çizilir (gerçekte de CenterOwner açılır).</summary>
    private static void TrendBindir(Window host)
    {
        var kayitTip = SureTakip.GetNestedType("CalismaKaydi")!;
        object Oz(object k, string ad) => kayitTip.GetProperty(ad)!.GetValue(k)!;
        var liste = ((System.Collections.IEnumerable)SureTakip.GetMethod("KayitlariOku")!.Invoke(null, null)!).Cast<object>();
        var kayit = liste.First(k => (bool)Oz(k, "Tamamlandi") && (string)Oz(k, "Duraklama") != "-" && !((string)Oz(k, "Saatler")).Contains('?'));
        var veri = SureTakip.GetMethod("TrendOku")!.Invoke(null, [Oz(kayit, "TrendYolu")]);

        var tip = Uygulama.GetType("AmerikaKamaraFirin.View.TrendPenceresi")!;
        var trend = (Window)Activator.CreateInstance(tip, BindingFlags.Instance | BindingFlags.NonPublic, null, [kayit, veri], null)!;
        var icerik = (UIElement)trend.Content;
        trend.Content = null;
        var ust = new Border { Child = icerik, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        TextElement.SetFontFamily(ust, trend.FontFamily);
        trend.Close();

        var kok = (Border)host.Content;
        var alt = kok.Child;
        kok.Child = null;
        var grid = new Grid();
        grid.Children.Add(alt);
        grid.Children.Add(ust);
        kok.Child = grid;
        Shot.Pump(600);
    }

    private static void Temizle()
    {
        foreach (var f in new[] { "CalismaKayitlari.csv", "SureDurumu.json", "AktifRecete.json" })
            try { File.Delete(Path.Combine(BaseDir, f)); } catch { }
        try { Directory.Delete(Path.Combine(BaseDir, "Kayitlar"), true); } catch { }
    }
}
