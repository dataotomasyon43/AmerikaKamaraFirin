using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using AmerikaKamaraFirin;
using AmerikaKamaraFirin.View.Modern;

namespace MYG.Screenshots;

// GEÇİCİ T12 kontrol aracı. PLC'ye bağlanmaz; Plc alanları reflection ile set edilir.
internal static class Program
{
    private static readonly Type PlcType = typeof(App).Assembly.GetType("AmerikaKamaraFirin.Plc")!;
    static void P(string f, object v) => PlcType.GetField(f, BindingFlags.Static | BindingFlags.Public)!.SetValue(null, v);
    static string Base => AppDomain.CurrentDomain.BaseDirectory;

    [STAThread]
    private static int Main(string[] args)
    {
        var outDir = Path.GetFullPath(args[0]);
        Directory.CreateDirectory(outDir);
        try
        {
            Shot.Watchdog(120);
            var tr = new CultureInfo("tr-TR");
            CultureInfo.DefaultThreadCurrentCulture = tr; CultureInfo.DefaultThreadCurrentUICulture = tr;
            Thread.CurrentThread.CurrentCulture = tr; Thread.CurrentThread.CurrentUICulture = tr;
            Shot.UseResourcesOf(typeof(App).Assembly);
            var app = new App(); app.InitializeComponent(); Shot.SkipAppStartup();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            var rd = Path.Combine(Base, "Recipes");
            if (Directory.Exists(rd)) Directory.Delete(rd, true);
            Directory.CreateDirectory(rd);
            var r = new Recete { Adi = "Glaze firing" };
            r.Adimlar.Add(new Adim { AdimNo = 1, HedefSicaklik1 = 1000, HedefSicaklik2 = 1000, SureDakika = 520 });
            r.Adimlar.Add(new Adim { AdimNo = 2, HedefSicaklik1 = 1000, HedefSicaklik2 = 1000, SureDakika = 30 });
            File.WriteAllText(Path.Combine(rd, "1.json"), JsonSerializer.Serialize(r));
            var z = new Recete { Adi = "Zero" };
            z.Adimlar.Add(new Adim { AdimNo = 1 });
            File.WriteAllText(Path.Combine(rd, "2.json"), JsonSerializer.Serialize(z));
            File.WriteAllText(Path.Combine(Base, "settings.xml"), "<Settings><Damper1>35</Damper1><Damper2>40</Damper2><MinTemp>150</MinTemp><Frekans>50</Frekans><TempFark>15</TempFark><ModernAcik>0</ModernAcik></Settings>");
            try { File.Delete(Globals.LiveDataJsonPath); } catch { }

            // Kapılar
            P("r_solKapiKapali", false); P("r_solKapiAcik", true); P("r_solKapiAssada", true); P("r_solKapiYukarda", false);
            P("r_sagKapiKapali", false); P("r_sagKapiAcik", true); P("r_sagKapiAssada", true); P("r_sagKapiYukarda", false);
            P("r_veriGeldi", true);
            P("r_Tc1", 24); P("r_Tc2", 23); P("r_damper1", 70); P("r_damper3", 80);

            // 1) durmuş
            Globals.comboIndex = 0;
            Snap(outDir, "01-durmus.png", () => { P("r_firinDurum", false); P("r_total_elapsed_time", 0); });

            // 2) çalışıyor
            Globals.LiveDataList = new List<LiveDataPoint>();
            for (int t = 0; t <= 19200; t += 600) Globals.LiveDataList.Add(new LiveDataPoint { Time = t, Tc1 = 25 + t * 0.03, Tc2 = 20 + t * 0.029 });
            Snap(outDir, "02-calisiyor.png", () =>
            {
                P("r_firinDurum", true); P("r_total_elapsed_time", 19200); P("r_elapsedTime", 16200); P("r_step", 1);
                P("r_Tc1", 577); P("r_Tc2", 561); P("r_Tc1recete", 577); P("r_Tc2recete", 577); P("r_akim1Ort", 18); P("r_akim2Ort", 17);
                P("r_damper1", 0); P("r_damper3", 0); P("w_soldoorup", true); P("r_solKapiAcik", false); P("r_solKapiKapali", true);
            });

            // 3) duraklatıldı + geçersiz adım
            Snap(outDir, "03-duraklatildi-gecersizadim.png", () => { P("r_firinDurum", false); P("r_step", 57); });

            // 4) sıfır reçete
            Globals.comboIndex = 1;
            Globals.LiveDataList.Clear();
            Snap(outDir, "04-sifir-recete.png", () => { P("r_firinDurum", true); P("r_step", 0); });

            // 5) açık tema, çalışıyor
            Globals.comboIndex = 0;
            File.WriteAllText(Path.Combine(Base, "settings.xml"), "<Settings><Damper1>35</Damper1><Damper2>40</Damper2><MinTemp>150</MinTemp><Frekans>50</Frekans><TempFark>15</TempFark><ModernAcik>1</ModernAcik></Settings>");
            for (int t = 0; t <= 19200; t += 600) Globals.LiveDataList.Add(new LiveDataPoint { Time = t, Tc1 = 25 + t * 0.03, Tc2 = 20 + t * 0.029 });
            Snap(outDir, "05-acik.png", () => { P("r_firinDurum", true); P("r_step", 0); });

            Directory.Delete(rd, true);
            Environment.Exit(0);
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); Environment.Exit(1); return 1; }
    }

    static void Snap(string outDir, string name, Action setup)
    {
        setup();
        var w = new ModernMainWindow();
        var host = Shot.Adopt(w, 1024, 768);
        Shot.Pump(1000);
        var frame = (Frame)w.FindName("Pages");
        frame.Content.GetType().GetMethod("TimerAction")!.Invoke(frame.Content, null);
        Shot.Pump(300);
        Shot.Save(host, Path.Combine(outDir, name));
        Console.WriteLine(name);
        host.Close();
    }
}
