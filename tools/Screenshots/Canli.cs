using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using AmerikaKamaraFirin;
using AmerikaKamaraFirin.View;
using AmerikaKamaraFirin.View.Modern;

namespace MYG.Screenshots;

/// <summary>
/// Canlı demo (AmerikaKamaraFirin.Screenshots.exe --canli): arayüzü gerçek pencere olarak uydurma fırın değerleriyle açar.
/// Siemens PLC'ye BAĞLANILMAZ: Loading penceresi oluşturulmaz, MainWindow/ModernMainWindow'un Loaded olayı (PLC döngüsü) çalışmaz.
/// PLC'nin yapacağı işi (süre sayma, adım geçişi, sıcaklık) küçük bir benzetim yapar; ekran zamanlayıcısı (UItimerTick) elle çağrılır.
/// Bütün dosyalar aracın çıktı klasörüne yazılır, gerçek kurulumdaki dosyalara dokunulmaz.
/// </summary>
internal static class Canli
{
    private static readonly Type PlcType = typeof(App).Assembly.GetType("AmerikaKamaraFirin.Plc")!;
    private static Window host;
    private static object pencere;
    private static bool modern = true;
    private static bool calisiyor, duraklatildi;
    private static double toplam, adimGecen, tc1 = 24, tc2 = 23;
    private static int adim;
    private static int hiz = 60;
    private static Recete recete;
    private static TextBlock durumYazi;

    public static void Calistir()
    {
        var tr = new CultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = tr;
        CultureInfo.DefaultThreadCurrentUICulture = tr;
        Thread.CurrentThread.CurrentCulture = tr;
        Thread.CurrentThread.CurrentUICulture = tr;
        Environment.CurrentDirectory = AppDomain.CurrentDomain.BaseDirectory;

        Shot.UseResourcesOf(typeof(App).Assembly);
        var app = new App();
        app.InitializeComponent();
        Shot.SkipAppStartup();
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

        Demo.CreateRecipes();
        Demo.FillStopped();
        foreach (var f in new[] { "SureDurumu.json", "AktifRecete.json", "status_log.txt" })
            try { File.Delete(f); } catch { }
        OrnekKayitlar();
        Program.SetPlc("durumOkundu", true);
        // Ana sayfa canlı trendi "PLC okundu" bilgisine bakar. PLC döngüsü olmadığı için yazma yine yapılmaz (plcyazokundu false).
        Program.SetPlc("plcokundu", true);
        Globals.plcConnected = true;
        Globals.seciliRecete = Demo.FirstRecipe;

        PencereAc();
        KontrolPaneli();

        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        timer.Tick += (_, _) => Tik();
        timer.Start();
        Dispatcher.Run();
    }

    private static void PencereAc()
    {
        host?.Close();
        if (modern)
        {
            var w = new ModernMainWindow();
            ((ComboBox)w.FindName("cmbLanguage")).SelectedIndex = 1;
            pencere = w;
            host = Shot.Adopt(w, 1024, 768);
        }
        else
        {
            var w = new MainWindow { ActivePage = "btnMainPage" };
            ((ComboBox)w.FindName("cmbLanguage")).SelectedIndex = 1;
            var frame = (Frame)w.FindName("Pages");
            frame.StopLoading();
            pencere = w;
            host = Shot.Adopt(w, 1024, 768);
            frame.Navigate(new MainPage());
        }
        var icerik = (FrameworkElement)host.Content;
        icerik.Width = 1024;
        icerik.Height = 768;
        host.WindowStyle = WindowStyle.SingleBorderWindow;
        host.ResizeMode = ResizeMode.CanMinimize;
        host.SizeToContent = SizeToContent.WidthAndHeight;
        host.Title = $"Kamara Fırın DEMO ({(modern ? "modern" : "klasik")}) - PLC bağlı değil, değerler uydurma";
        host.ShowInTaskbar = true;
        host.Left = 20;
        host.Top = 10;
        host.Activate();
    }

    private static void KontrolPaneli()
    {
        var panel = new StackPanel { Margin = new Thickness(12) };
        Button B(string yazi, Action is_)
        {
            var b = new Button { Content = yazi, Height = 40, Margin = new Thickness(0, 0, 0, 8), FontSize = 15 };
            b.Click += (_, _) => is_();
            panel.Children.Add(b);
            return b;
        }
        B("Başlat", () =>
        {
            if (calisiyor) return;
            recete = Globals.seciliRecete ?? Demo.FirstRecipe;
            calisiyor = true; duraklatildi = false;
            toplam = adimGecen = 0; adim = 0;
            Globals.LiveDataList.Clear();
            Globals.lastRecordedTime = 0;
        });
        B("Duraklat (Stop)", () => { if (calisiyor) duraklatildi = true; });
        B("Devam (Start)", () => duraklatildi = false);
        B("Sonraki adıma atla", () => { if (calisiyor) adimGecen = 1e9; });
        B("Sıfırla (yarıda kes)", () => Bitir(false));

        panel.Children.Add(new TextBlock { Text = "Hız (1 sn gerçek = ? sn fırın):", Margin = new Thickness(0, 6, 0, 4) });
        var hizSec = new ComboBox { Height = 32, FontSize = 15, Margin = new Thickness(0, 0, 0, 8) };
        foreach (var h in new[] { 1, 10, 60, 300 }) hizSec.Items.Add(h + "x");
        hizSec.SelectedIndex = 2;
        hizSec.SelectionChanged += (_, _) => hiz = new[] { 1, 10, 60, 300 }[hizSec.SelectedIndex];
        panel.Children.Add(hizSec);

        B("Klasik / Modern değiştir", () => { modern = !modern; PencereAc(); });
        durumYazi = new TextBlock { Margin = new Thickness(0, 8, 0, 0), FontFamily = new System.Windows.Media.FontFamily("Consolas"), FontSize = 14 };
        panel.Children.Add(durumYazi);

        var w = new Window
        {
            Title = "Demo kontrol",
            Content = panel,
            Width = 260,
            SizeToContent = SizeToContent.Height,
            Topmost = true,
            ResizeMode = ResizeMode.NoResize,
            Left = SystemParameters.WorkArea.Right - 280,
            Top = 20,
        };
        w.Closed += (_, _) => Environment.Exit(0);
        w.Show();
    }

    private static void Bitir(bool tamam)
    {
        calisiyor = duraklatildi = false;
        toplam = adimGecen = 0;
        adim = 0;
        Globals.SonCalismaVerisi = Globals.LiveDataList.ToList(); // PLC döngüsü de böyle yapar (Plc.UpdateLiveTempData)
        Globals.LiveDataList.Clear();
        Globals.lastRecordedTime = 0;
        if (tamam) Program.SetPlc("r_receteTamam", true);
    }

    private static void Tik()
    {
        Program.SetPlc("r_receteTamam", false);
        if (calisiyor && !duraklatildi)
        {
            double dt = 0.7 * hiz;
            adimGecen += dt;
            toplam += dt;
            if (adimGecen >= recete.Adimlar[adim].SureDakika * 60)
            {
                adim++;
                adimGecen = 0;
                if (adim >= recete.Adimlar.Count) Bitir(true);
            }
        }

        bool isitiyor = calisiyor && !duraklatildi;
        if (isitiyor)
        {
            tc1 = Hedef(a => a.HedefSicaklik1) - 3 + 2 * Math.Sin(toplam / 190);
            tc2 = Hedef(a => a.HedefSicaklik2) - 5 + 2 * Math.Sin(toplam / 230 + 1);
        }
        else
        {
            tc1 = Math.Max(24, tc1 - 0.02 * hiz);
            tc2 = Math.Max(23, tc2 - 0.02 * hiz);
        }

        Program.SetPlc("r_firinDurum", isitiyor);
        Program.SetPlc("r_total_elapsed_time", (int)toplam);
        Program.SetPlc("r_elapsedTime", (int)adimGecen);
        Program.SetPlc("r_step", adim);
        Program.SetPlc("r_Tc1", (int)Math.Round(tc1));
        Program.SetPlc("r_Tc2", (int)Math.Round(tc2));
        Program.SetPlc("r_Tc1recete", calisiyor ? (int)Hedef(a => a.HedefSicaklik1) : 0);
        Program.SetPlc("r_Tc2recete", calisiyor ? (int)Hedef(a => a.HedefSicaklik2) : 0);
        Program.SetPlc("r_akim1Ort", isitiyor ? 18 : 0);
        Program.SetPlc("r_akim2Ort", isitiyor ? 17 : 0);

        if (isitiyor)
            PlcType.GetMethod("UpdateLiveTempData")!.Invoke(null, [recete.Adimlar.Sum(a => a.SureDakika) * 60.0, 1000]);

        pencere.GetType().GetMethod("UItimerTick", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(pencere, [null, EventArgs.Empty]);

        durumYazi.Text = !calisiyor ? "Fırın: durdu" :
            $"Fırın: {(duraklatildi ? "DURAKLADI" : "çalışıyor")}\nAdım {adim + 1}/{recete.Adimlar.Count}\nToplam {TimeSpan.FromSeconds((int)toplam).ToString(@"hh\:mm\:ss")}";
    }

    /// <summary>Reçetenin o andaki rampa hedefi (PLC'deki rampa hesabına benzer).</summary>
    private static double Hedef(Func<Adim, int> sicaklik)
    {
        if (recete == null) return 25;
        double basla = 0, onceki = 25;
        foreach (var a in recete.Adimlar)
        {
            double bitis = basla + a.SureDakika * 60;
            if (toplam <= bitis) return onceki + (sicaklik(a) - onceki) * (toplam - basla) / (bitis - basla);
            basla = bitis;
            onceki = sicaklik(a);
        }
        return onceki;
    }

    /// <summary>Örnek kayıt için uydurma trend dosyası (SureTakip.TrendKaydi biçiminde): reçete rampası + gürültü.</summary>
    private static void OrnekTrend(string yol, string receteAdi, int calismaSn, int durSayi, Random rnd)
    {
        var r = Demo.Recipes.FirstOrDefault(x => x.Adi == receteAdi) ?? Demo.FirstRecipe;
        double toplamSn = r.Adimlar.Sum(a => a.SureDakika * 60.0), aralik = toplamSn / 1000;
        double H(double t, Func<Adim, int> s)
        {
            double basla = 0, onceki = 25;
            foreach (var a in r.Adimlar)
            {
                double bitis = basla + a.SureDakika * 60;
                if (t <= bitis) return onceki + (s(a) - onceki) * (t - basla) / (bitis - basla);
                basla = bitis; onceki = s(a);
            }
            return onceki;
        }
        double faz = rnd.NextDouble() * 6, k1 = 1 + rnd.NextDouble() * 2, k2 = 2 + rnd.NextDouble() * 3;
        var noktalar = new List<LiveDataPoint>();
        for (double t = 0; t <= calismaSn; t += aralik)
        {
            // Isınmada biraz geride kalır, sabit sıcaklıkta hafif salınır
            noktalar.Add(new LiveDataPoint
            {
                Time = t,
                Tc1 = Math.Round(H(t, a => a.HedefSicaklik1) - k1 + 2.2 * Math.Sin(t / 170 + faz) + rnd.NextDouble() - 0.5, 1),
                Tc2 = Math.Round(H(t, a => a.HedefSicaklik2) - k2 + 2.0 * Math.Sin(t / 210 + faz + 1) + rnd.NextDouble() - 0.5, 1),
            });
        }
        var duraklamalar = Enumerable.Range(1, durSayi).Select(i => (int)(calismaSn * i / (durSayi + 1.0))).ToList();
        File.WriteAllText(yol, System.Text.Json.JsonSerializer.Serialize(new { Recete = r, Noktalar = noktalar, Duraklamalar = duraklamalar }));
    }

    /// <summary>Kayıtlar sayfası boş görünmesin diye geçmiş günlerden uydurma çalışmalar.</summary>
    internal static void OrnekKayitlar()
    {
        string yol = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CalismaKayitlari.csv");
        var s = new StringBuilder("Baslama;Bitis;BaslamaTahmini;Recete;Adim;AdimSayisi;CalismaSn;DuraklamaSn;DuraklamaSayisi;MaxTc1;MaxTc2;Sonuc\r\n");
        var bugun = DateTime.Today;
        string klasor = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Kayitlar");
        if (Directory.Exists(klasor)) Directory.Delete(klasor, true);
        Directory.CreateDirectory(klasor);
        var rnd = new Random(7);

        void K(int gun, int saat, int dk, string ad, int yapilan, int adimSayi, int calismaDk, int durDk, int durSayi, int m1, int m2, bool tamam, bool bitisBilinmiyor = false)
        {
            var bas = bugun.AddDays(-gun).AddHours(saat).AddMinutes(dk);
            OrnekTrend(Path.Combine(klasor, bas.ToString("yyyy-MM-dd_HHmmss") + ".json"), ad, calismaDk * 60, durSayi, rnd);
            var bit = bas.AddMinutes(calismaDk + durDk);
            s.Append($"{bas:yyyy-MM-dd HH:mm:ss};{(bitisBilinmiyor ? "" : bit.ToString("yyyy-MM-dd HH:mm:ss"))};0;{ad};{yapilan};{adimSayi};{calismaDk * 60};{durDk * 60};{durSayi};{m1};{m2};{(tamam ? "T" : "K")}\r\n");
        }
        K(7, 7, 30, Demo.Recipes[0].Adi, 5, 5, 240, 0, 0, 243, 237, true);
        K(6, 8, 5, Demo.Recipes[1].Adi, 4, 4, 165, 12, 1, 212, 207, true);
        K(5, 7, 45, Demo.Recipes[2].Adi, 2, 4, 70, 0, 0, 226, 219, false);
        K(5, 10, 10, Demo.Recipes[2].Adi, 4, 4, 220, 25, 2, 242, 239, true);
        K(3, 6, 50, Demo.Recipes[0].Adi, 5, 5, 240, 8, 1, 241, 236, true, bitisBilinmiyor: true);
        K(2, 22, 15, Demo.Recipes[1].Adi, 4, 4, 165, 0, 0, 211, 206, true);
        K(1, 8, 0, Demo.Recipes[0].Adi, 3, 5, 130, 41, 3, 222, 216, false);
        File.WriteAllText(yol, s.ToString(), new UTF8Encoding(true));
    }
}
