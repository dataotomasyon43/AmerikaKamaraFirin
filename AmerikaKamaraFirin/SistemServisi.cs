using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace AmerikaKamaraFirin
{
    /// <summary>
    /// Makinadaki PC için: uygulama açıkken uyku/ekran kilidi yok, Windows açılınca otomatik başlama,
    /// çökünce kendini yeniden başlatma, aynı anda tek kopya. bin klasöründen (geliştirme) çalışırken
    /// başlangıca eklenmez ve çökünce yeniden başlamaz.
    /// </summary>
    internal static class SistemServisi
    {
        [DllImport("kernel32.dll")]
        private static extern uint SetThreadExecutionState(uint esFlags);
        private const uint ES_CONTINUOUS = 0x80000000, ES_SYSTEM_REQUIRED = 0x1, ES_DISPLAY_REQUIRED = 0x2;

        private const string RunAnahtari = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunAdi = "AmerikaKamaraFirin";
        private const string YenidenArgumani = "--yeniden";

        private static Mutex? tekKopya;
        private static bool cokuyor;

        public static bool BinKlasoru => AppContext.BaseDirectory.Contains(@"\bin\", StringComparison.OrdinalIgnoreCase);
        private static string ExeYolu => Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "AmerikaKamaraFirin.exe");
        private static string CokmeKaydi => Path.Combine(AppContext.BaseDirectory, "cokme_log.txt");
        private static string CokmeSayaci => Path.Combine(AppContext.BaseDirectory, "cokme_sayac.txt");

        /// <summary>App.OnStartup başında çağrılır. false dönerse başka kopya açık: uygulama kapanmalı.</summary>
        public static bool Baslat(Application app, string[] argumanlar)
        {
            // Başlangıçtan (Run) açılınca çalışma klasörü System32 olur; lang.txt, status_log.txt göreli yolla okunuyor.
            Environment.CurrentDirectory = AppContext.BaseDirectory;

            if (!TekKopya(argumanlar.Contains(YenidenArgumani))) return false;

            // Uygulama açıkken uyku, ekran koruyucu ve boşta kalma kilidi devreye girmez; kapanınca kendiliğinden kalkar.
            try { SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED); } catch { }

            if (!BinKlasoru) BaslangicaEkle();

            app.DispatcherUnhandledException += (_, e) =>
            {
                e.Handled = true;
                Coktu(e.Exception);
            };
            AppDomain.CurrentDomain.UnhandledException += (_, e) => Coktu(e.ExceptionObject as Exception);
            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                Kaydet(e.Exception, "gözlenmeyen görev hatası (uygulama devam etti)");
                e.SetObserved();
            };
            return true;
        }

        /// <summary>İkinci kopya açılmaz (başlangıç kısayolu + Run gibi çift başlatmaya karşı). Yeniden başlatmada eski kopyanın kapanması beklenir.</summary>
        private static bool TekKopya(bool yenidenBaslatma)
        {
            tekKopya = new Mutex(true, @"Global\AmerikaKamaraFirinHMI", out bool ilk);
            if (ilk) return true;
            try
            {
                return yenidenBaslatma && tekKopya.WaitOne(TimeSpan.FromSeconds(20));
            }
            catch (AbandonedMutexException)
            {
                return true; // önceki kopya çöküp kapanmış
            }
        }

        private static void BaslangicaEkle()
        {
            try
            {
                using var anahtar = Registry.CurrentUser.CreateSubKey(RunAnahtari);
                string deger = $"\"{ExeYolu}\"";
                if (anahtar.GetValue(RunAdi) as string != deger) anahtar.SetValue(RunAdi, deger);
            }
            catch (Exception ex)
            {
                Kaydet(ex, "başlangıca eklenemedi");
            }
        }

        private static void Coktu(Exception? ex)
        {
            if (cokuyor) return;
            cokuyor = true;
            Kaydet(ex, "beklenmeyen hata, uygulama kapanıyor");

            if (!BinKlasoru && SikCokmuyor())
            {
                try
                {
                    Process.Start(new ProcessStartInfo(ExeYolu, YenidenArgumani)
                    {
                        UseShellExecute = false,
                        WorkingDirectory = AppContext.BaseDirectory,
                    });
                }
                catch (Exception e2) { Kaydet(e2, "yeniden başlatılamadı"); }
            }
            Environment.Exit(1);
        }

        /// <summary>10 dakikada 3'ten fazla çökme olursa yeniden başlatma durur (sürekli açılıp kapanmasın).</summary>
        private static bool SikCokmuyor()
        {
            try
            {
                var simdi = DateTime.Now;
                var son = (File.Exists(CokmeSayaci) ? File.ReadAllLines(CokmeSayaci) : Array.Empty<string>())
                    .Select(s => DateTime.TryParse(s, out var t) ? t : DateTime.MinValue)
                    .Where(t => simdi - t < TimeSpan.FromMinutes(10)).ToList();
                if (son.Count >= 3)
                {
                    Kaydet(null, "10 dakikada 3 kez çöktü, yeniden başlatılmadı");
                    return false;
                }
                son.Add(simdi);
                File.WriteAllLines(CokmeSayaci, son.Select(t => t.ToString("yyyy-MM-dd HH:mm:ss")));
                return true;
            }
            catch { return true; }
        }

        private static void Kaydet(Exception? ex, string olay)
        {
            try { File.AppendAllText(CokmeKaydi, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {olay}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}"); }
            catch { }
        }
    }
}
