using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using AmerikaKamaraFirin;
using AmerikaKamaraFirin.View;
using AmerikaKamaraFirin.View.Modern;

namespace MYG.Screenshots;

/// <summary>
/// Amerika Kamara Fırın ekran görüntüleri. Kullanım: AmerikaKamaraFirin.Screenshots.exe &lt;çıktı klasörü&gt;
/// Siemens PLC'ye BAĞLANILMAZ ve PLC'ye hiçbir değer yazılmaz: Loading penceresi hiç oluşturulmaz, MainWindow gösterilmediği için
/// PLC döngüsü (MainWindow_Loaded) başlamaz. PLC'den okunan değerler Plc sınıfının statik alanlarına reflection ile doğrudan yazılır.
/// Reçeteler ve ayar dosyaları uygulamanın çalışma klasörüne (bu aracın çıktı klasörü) uydurma veriyle kurulur.
/// </summary>
internal static class Program
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static readonly Type PlcType = typeof(App).Assembly.GetType("AmerikaKamaraFirin.Plc")!;

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--canli")
        {
            Canli.Calistir(); // tools\demo.ps1: arayüzü uydurma verilerle canlı açar (PLC'ye bağlanmaz)
            return 0;
        }

        bool kilavuz = args.Length > 0 && args[0] == "--kilavuz"; // kullanım kılavuzu resimleri (Kilavuz.cs)
        if (kilavuz) args = args[1..];
        var outDir = Path.GetFullPath(args.Length > 0 ? args[0] : Path.Combine("docs", "screenshots"));
        try
        {
            Shot.Watchdog(120);
            var tr = new CultureInfo(args.Length > 1 ? args[1] : "tr-TR");
            CultureInfo.DefaultThreadCurrentCulture = tr;
            CultureInfo.DefaultThreadCurrentUICulture = tr;
            Thread.CurrentThread.CurrentCulture = tr;
            Thread.CurrentThread.CurrentUICulture = tr;

            // lang.txt ve status_log.txt göreli yolla okunur/yazılır: gerçek dosyalara dokunulmasın
            Environment.CurrentDirectory = AppDomain.CurrentDomain.BaseDirectory;

            Shot.UseResourcesOf(typeof(App).Assembly);
            // Uygulamanın kaynakları (App.xaml) yüklenir ama açılış kodu (StartupUri = Loading: PLC bağlantısı) ÇALIŞMAZ
            var app = new App();
            app.InitializeComponent();
            Shot.SkipAppStartup();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            Demo.CreateRecipes();
            Demo.FillPlcValues();

            if (kilavuz)
            {
                Kilavuz.Cek(outDir);
                Demo.Cleanup();
                Environment.Exit(0);
                return 0;
            }

            // 1) Ana fırın operatör ekranı + canlı sıcaklık trendi
            var window = NewWindow("btnMainPage");
            var host = Shot.Adopt(window, 1024, 768);
            var frame = (Frame)window.FindName("Pages");
            frame.Navigate(new MainPage());
            Shot.Pump(1200);
            Demo.CallTimerAction(frame.Content); // Plc alanlarından etiketleri doldurur (PLC okumaz)
            Shot.Pump(300);
            Console.WriteLine("adım: ana ekran");
            Shot.Save(host, Path.Combine(outDir, "01-ana-ekran.png"));
            host.Close();

            // 2) Reçete ekranı
            window = NewWindow("btnRecipe");
            host = Shot.Adopt(window, 1024, 768);
            frame = (Frame)window.FindName("Pages");
            frame.Navigate(new Recipe());
            Shot.Pump(800);
            Console.WriteLine("adım: reçeteler");
            Shot.Save(host, Path.Combine(outDir, "02-receteler.png"));
            host.Close();

            // 3) Alarm ekranı (uydurma 2 kayıt; Globals.UpdateStatus çağrılmaz, log dosyasına yazılmaz)
            Demo.FillAlarms();
            window = NewWindow("btnAlarms");
            host = Shot.Adopt(window, 1024, 768);
            frame = (Frame)window.FindName("Pages");
            var alarms = new Alarms();
            frame.Navigate(alarms);
            Shot.Pump(800);
            alarms.TimerAction();
            Shot.Pump(300);
            Console.WriteLine("adım: alarmlar");
            Shot.Save(host, Path.Combine(outDir, "03-alarmlar.png"));
            host.Close();

            ModernShots(Path.Combine(outDir, "modern"));

            Demo.Cleanup();
            Environment.Exit(0);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            Environment.Exit(1);
            return 1;
        }
    }

    /// <summary>Modern tema ekranları (dosya numaraları docs/tasarim ile aynı).</summary>
    private static void ModernShots(string dir)
    {
        Demo.Cleanup();
        Demo.CreateRecipes();

        Demo.FillStopped();
        ModernShot(dir, "01-ana-sayfa-durmus.png", null);

        Demo.FillPlcValues();
        ModernShot(dir, "02-ana-sayfa-calisiyor.png", null);

        Demo.FillAlarms();
        SetPlc("r_siren", true);
        ModernShot(dir, "03-ana-sayfa-alarm.png", null);
        ModernShot(dir, "06-alarmlar.png", "btnAlarms");
        Demo.CreateStatusLog();
        ModernShot(dir, "07-gecmis-alarmlar.png", "btnAlarms", page => Click(page, "btnGecmis"));

        Globals.HataIcerigi = "";
        SetPlc("r_siren", false);
        ModernShot(dir, "04-receteler.png", "btnRecipe");
        ModernEditShot(dir, "05-recete-duzenle.png");

        // Ayarlar tasarımdaki gibi fırın durmuşken
        Demo.FillStopped();
        ModernShot(dir, "08-ayarlar.png", "btnSettings");
        ModernShot(dir, "09-ayarlar-servis.png", "btnSettings", page =>
        {
            ((UIElement)page.FindName("satirMinTemp")).Visibility = Visibility.Visible;
            ((UIElement)page.FindName("satirTempFark")).Visibility = Visibility.Visible;
            ((UIElement)page.FindName("satirGuncelle")).Visibility = Visibility.Visible;
            ((TextBlock)page.FindName("txtSurum")).Text = "v1.0.0";
        });

        // Açık tema tasarımı (10) fırın durmuşken
        MainPage.SetSetting("ModernAcik", 1);
        ModernShot(dir, "10-acik-tema.png", null);
        MainPage.SetSetting("ModernAcik", 0);
    }

    private static int Dil => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" ? 1 : 0;

    internal static Window OpenModern(string navButton, out ModernMainWindow window)
    {
        window = new ModernMainWindow(); // Loaded çalışmaz: zamanlayıcılar ve PLC döngüsü başlamaz
        ((ComboBox)window.FindName("cmbLanguage")).SelectedIndex = Dil; // TR/EN
        var host = Shot.Adopt(window, 1024, 768);
        if (navButton != null)
            Invoke(window, "btnNavbar_Click", window.FindName(navButton), new RoutedEventArgs());
        Shot.Pump(800);
        return host;
    }

    private static void ModernShot(string dir, string file, string navButton, Action<Page> prepare = null)
    {
        var host = OpenModern(navButton, out var window);
        prepare?.Invoke((Page)((Frame)window.FindName("Pages")).Content);
        Invoke(window, "UItimerTick", null, EventArgs.Empty); // alarm çubuğu, sayfa TimerAction'ı, geri sayım
        Shot.Pump(300);
        Shot.Save(host, Path.Combine(dir, file));
        host.Close();
    }

    /// <summary>Düzenleme penceresi modaldır: içeriği reçeteler sayfasının üstüne bindirilip çizilir.</summary>
    private static void ModernEditShot(string dir, string file)
    {
        var host = OpenModern("btnRecipe", out _);

        var edit = new ModernReceteDuzenle(Demo.FirstRecipe);
        var content = (UIElement)edit.Content;
        var resources = edit.Resources;
        edit.Content = null;
        edit.Resources = new ResourceDictionary();
        var overlay = new Border { Background = edit.Background, Child = content, Resources = resources };
        TextElement.SetFontFamily(overlay, edit.FontFamily);

        var root = (Border)host.Content;
        var main = root.Child;
        root.Child = null;
        var grid = new Grid();
        grid.Children.Add(main);
        grid.Children.Add(overlay);
        root.Child = grid;

        Shot.Pump(800);
        Shot.Save(host, Path.Combine(dir, file));
        host.Close();
    }

    private static void Click(Page page, string button)
    {
        ((Button)page.FindName(button)).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Shot.Pump(300);
    }

    internal static void Invoke(object target, string method, params object[] args) =>
        target.GetType().GetMethod(method, Private)!.Invoke(target, args);

    internal static MainWindow NewWindow(string activePage)
    {
        var window = new MainWindow(); // yalnızca InitializeComponent; Loaded olayı (PLC zamanlayıcıları) pencere gösterilmediği için çalışmaz
        window.ActivePage = activePage;
        ((ComboBox)window.FindName("cmbLanguage")).SelectedIndex = Dil; // TR/EN (ilkacilis=true olduğundan lang.txt yazılmaz/yeniden başlatma olmaz)
        // Frame'in XAML'deki Source="/View/MainPage.xaml" yönlendirmesi sıraya alınmıştır; iptal edip sayfa nesnesiyle kendimiz yönlendiririz
        ((Frame)window.FindName("Pages")).StopLoading();
        return window;
    }

    internal static void SetPlc(string field, object value) =>
        PlcType.GetField(field, BindingFlags.Static | BindingFlags.Public)!.SetValue(null, value);
}

internal static class Demo
{
    private static string BaseDir => AppDomain.CurrentDomain.BaseDirectory;
    private static string RecipesDir => Path.Combine(BaseDir, "Recipes");

    private static Recete R(string name, params (int t1, int t2, int min, int b1, int b2)[] steps)
    {
        var r = new Recete { Adi = name };
        for (var i = 0; i < steps.Length; i++)
        {
            r.Adimlar.Add(new Adim
            {
                AdimNo = i + 1, HedefSicaklik1 = steps[i].t1, HedefSicaklik2 = steps[i].t2,
                SureDakika = steps[i].min, BacaAciklik1 = steps[i].b1, BacaAciklik2 = steps[i].b2,
            });
        }
        return r;
    }

    private static string Ad(string tr, string en) => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" ? tr : en;

    internal static readonly Recete[] Recipes =
    [
        R(Ad("Boya Kürü 240", "Paint Cure 240"), (180, 175, 40, 30, 30), (200, 195, 40, 35, 35), (220, 215, 60, 40, 40), (240, 235, 60, 40, 45), (200, 195, 40, 60, 60)),
        R(Ad("Kurutma 180-210", "Drying 180-210"), (180, 178, 30, 20, 20), (195, 190, 45, 25, 25), (210, 205, 60, 30, 30), (190, 188, 30, 50, 50)),
        R(Ad("Pişirim Yüksek", "High Bake"), (200, 195, 30, 30, 30), (225, 220, 60, 40, 40), (240, 238, 90, 45, 45), (210, 205, 40, 70, 70)),
    ];

    public static void CreateRecipes()
    {
        if (Directory.Exists(RecipesDir)) Directory.Delete(RecipesDir, recursive: true);
        Directory.CreateDirectory(RecipesDir);
        var options = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        for (var i = 0; i < Recipes.Length; i++)
        {
            File.WriteAllText(Path.Combine(RecipesDir, $"{i + 1}_{Globals.RemoveTurkishAndSpecialChars(Recipes[i].Adi)}.json"),
                JsonSerializer.Serialize(Recipes[i], options));
        }
        // MainPage.GetSetting ilk çağrıda settings.xml'i çalışma klasörüne varsayılanlarla kurar; burada demo değerlerle hazırlanır
        File.WriteAllText(Path.Combine(BaseDir, "settings.xml"),
            "<Settings><Damper1>35</Damper1><Damper2>40</Damper2><MinTemp>150</MinTemp><Frekans>50</Frekans><TempFark>15</TempFark></Settings>");
        Globals.comboIndex = 0;
    }

    /// <summary>Plc.PlcRead'in dolduracağı alanlar (reflection ile doğrudan). PLC okuma/yazma döngüsü ÇALIŞMAZ.</summary>
    public static void FillPlcValues()
    {
        const double elapsedSec = 7200; // 2 saat
        var recipe = Recipes[0];
        var live = BuildLiveData(recipe, elapsedSec, out var tc1, out var tc2);
        Globals.LiveDataList = live;
        Globals.lastRecordedTime = elapsedSec;

        // Reçete adımı: 120. dk -> 3. adım (indeks 2): 220/215 °C hedef
        var step = 2;
        Program.SetPlc("r_firinDurum", true);
        Program.SetPlc("r_veriGeldi", true);
        Program.SetPlc("r_step", step);
        Program.SetPlc("r_total_elapsed_time", (int)elapsedSec);
        Program.SetPlc("r_elapsedTime", 2400); // ilk iki adım 80 dk; aktif adımda 40 dk
        Program.SetPlc("r_Tc1", (int)Math.Round(tc1));
        Program.SetPlc("r_Tc2", (int)Math.Round(tc2));
        Program.SetPlc("r_Tc1recete", 213);
        Program.SetPlc("r_Tc2recete", 208);
        Program.SetPlc("r_damper1", 35);
        Program.SetPlc("r_damper3", 40);
        Program.SetPlc("r_akim1Ort", 18);
        Program.SetPlc("r_akim2Ort", 17);
        // Kapılar kapalı, aşağıda (assada)
        Program.SetPlc("r_solKapiKapali", true);
        Program.SetPlc("r_solKapiAcik", false);
        Program.SetPlc("r_solKapiAssada", true);
        Program.SetPlc("r_solKapiYukarda", false);
        Program.SetPlc("r_sagKapiKapali", true);
        Program.SetPlc("r_sagKapiAcik", false);
        Program.SetPlc("r_sagKapiAssada", true);
        Program.SetPlc("r_sagKapiYukarda", false);
        // plcokundu / plcyazokundu / plcyaz false kalır: TimerAction'daki PLC yazma dalları çalışmaz
    }

    private static List<LiveDataPoint> BuildLiveData(Recete recipe, double untilSec, out double lastTc1, out double lastTc2)
    {
        var list = new List<LiveDataPoint>();
        var sample = recipe.Adimlar.Sum(a => a.SureDakika) * 60 / 1000.0;
        lastTc1 = lastTc2 = 25;
        for (double t = 0; t <= untilSec; t += sample)
        {
            lastTc1 = Target(recipe, t, a => a.HedefSicaklik1) - 3 + 2 * Math.Sin(t / 190) + 1.2 * Math.Sin(t / 47);
            lastTc2 = Target(recipe, t, a => a.HedefSicaklik2) - 5 + 2 * Math.Sin(t / 230 + 1) + 1.2 * Math.Sin(t / 61);
            list.Add(new LiveDataPoint { Time = t, Tc1 = Math.Round(lastTc1, 1), Tc2 = Math.Round(lastTc2, 1) });
        }
        return list;
    }

    private static double Target(Recete recipe, double sec, Func<Adim, int> temp)
    {
        double start = 0, prevT = 25;
        foreach (var a in recipe.Adimlar)
        {
            var end = start + a.SureDakika * 60;
            if (sec <= end) return prevT + (temp(a) - prevT) * (sec - start) / (end - start);
            start = end;
            prevT = temp(a);
        }
        return prevT;
    }

    public static void CallTimerAction(object page) =>
        page.GetType().GetMethod("TimerAction")!.Invoke(page, null);

    public static void FillAlarms()
    {
        // Globals.UpdateStatus yerine alan doğrudan doldurulur (UpdateStatus status_log.txt'ye yazardı)
        Globals.HataBasligi = Ad("Bir Hatayla Karşılaşıldı!", "An error occurred!");
        Globals.HataIcerigi = "/2025-03-14 09:42:17 - " + Ad("Grup 2 Faz 3 akım hatası", "Group 2 Phase 3 current error")
                            + "/2025-03-14 09:47:03 - " + Ad("TC2 sıcaklık sensörü hatalı", "Group 2 Temperature Sensor Error");
    }

    public static Recete FirstRecipe => Recipes[0];

    /// <summary>Fırın durmuş: canlı veri yok, klepe ayarları settings.xml'den.</summary>
    public static void FillStopped()
    {
        FillPlcValues(); // kapılar ve klepeler
        Globals.LiveDataList = [];
        Globals.lastRecordedTime = 0;
        Program.SetPlc("r_firinDurum", false);
        Program.SetPlc("r_step", 0);
        Program.SetPlc("r_total_elapsed_time", 0);
        Program.SetPlc("r_Tc1", 24);
        Program.SetPlc("r_Tc2", 23);
        Program.SetPlc("r_Tc1recete", 0);
        Program.SetPlc("r_Tc2recete", 0);
        Program.SetPlc("r_akim1Ort", 0);
        Program.SetPlc("r_akim2Ort", 0);
        Program.SetPlc("w_surucuFrekans", (ushort)50);
        Program.SetPlc("w_minTemp", 150);
        Program.SetPlc("w_tcfarkhata", 15);
    }

    public static void CreateStatusLog() =>
        File.WriteAllLines(Path.Combine(BaseDir, "status_log.txt"),
        [
            "2025-03-12 16:05:11 - " + Ad("Fan termik hatası", "Fan overload fault"),
            "2025-03-13 08:30:45 - " + Ad("Acil stop basıldı", "Emergency Stop is Active"),
            "2025-03-14 09:42:17 - " + Ad("Grup 2 Faz 3 akım hatası", "Group 2 Phase 3 current error"),
            "2025-03-14 09:47:03 - " + Ad("TC2 sıcaklık sensörü hatalı", "Group 2 Temperature Sensor Error"),
        ]);

    public static void Cleanup()
    {
        try { File.Delete(Path.Combine(BaseDir, "status_log.txt")); } catch { }
        Globals.HataIcerigi = "";
        try { Directory.Delete(RecipesDir, recursive: true); } catch { }
        try { File.Delete(Path.Combine(BaseDir, "settings.xml")); } catch { }
    }
}
