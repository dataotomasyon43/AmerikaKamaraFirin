using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace AmerikaKamaraFirin
{
    /// <summary>
    /// GitHub Releases üzerinden elle güncelleme. Otomatik denetim yoktur.
    /// </summary>
    internal static class GuncellemeServisi
    {
        private const string SonSurumAdresi = "https://api.github.com/repos/dataotomasyon43/AmerikaKamaraFirin/releases/latest";
        private const string PaketAdi = "AmerikaKamaraFirin.zip";

        public static Version MevcutSurum =>
            Assembly.GetExecutingAssembly().GetName().Version is { } v ? new Version(v.Major, v.Minor, v.Build) : new Version(0, 0, 0);

        private static HttpClient Istemci()
        {
            var istemci = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
            istemci.DefaultRequestHeaders.UserAgent.ParseAdd("AmerikaKamaraFirin");
            return istemci;
        }

        /// <summary>Yeni sürüm varsa sürümü ve paket adresini, yoksa null döner.</summary>
        public static async Task<(Version Surum, string Adres)?> Denetle()
        {
            using var istemci = Istemci();
            using var belge = JsonDocument.Parse(await istemci.GetStringAsync(SonSurumAdresi));
            var kok = belge.RootElement;

            if (!Version.TryParse(kok.GetProperty("tag_name").GetString()?.TrimStart('v'), out var surum) || surum <= MevcutSurum)
                return null;

            foreach (var dosya in kok.GetProperty("assets").EnumerateArray())
                if (dosya.GetProperty("name").GetString() == PaketAdi)
                    return (surum, dosya.GetProperty("browser_download_url").GetString()!);

            return null;
        }

        /// <summary>
        /// Paketi indirip açar ve program kapandıktan sonra dosyaları kopyalayıp yeniden başlatan betiği çalıştırır.
        /// Çağıran taraf hemen ardından programı kapatmalıdır.
        /// </summary>
        public static async Task IndirVeKur(string adres)
        {
            string gecici = Path.Combine(Path.GetTempPath(), "AmerikaKamaraFirin_guncelleme");
            if (Directory.Exists(gecici)) Directory.Delete(gecici, true);
            string yeni = Path.Combine(gecici, "yeni");
            Directory.CreateDirectory(yeni);

            string zip = Path.Combine(gecici, PaketAdi);
            using (var istemci = Istemci())
                await File.WriteAllBytesAsync(zip, await istemci.GetByteArrayAsync(adres));
            ZipFile.ExtractToDirectory(zip, yeni);

            using var surec = Process.GetCurrentProcess();
            string exe = surec.MainModule!.FileName!;
            string hedef = AppDomain.CurrentDomain.BaseDirectory;

            // Program klasörüne yazılamıyorsa kapanmadan önce hata ver.
            string deneme = Path.Combine(hedef, "guncelleme.tmp");
            File.WriteAllText(deneme, "");
            File.Delete(deneme);

            static string T(string s) => "'" + s.Replace("'", "''") + "'";

            // Config.xml, settings.xml, reçeteler ve kayıtlar pakette olmadığı için korunur.
            string betik =
                $"Wait-Process -Id {surec.Id} -ErrorAction SilentlyContinue; " +
                $"try {{ Copy-Item -Path {T(Path.Combine(yeni, "*"))} -Destination {T(hedef)} -Recurse -Force -ErrorAction Stop }} " +
                $"catch {{ $_ | Out-File -FilePath {T(Path.Combine(hedef, "guncelleme_hata.txt"))} }}; " +
                $"Start-Process -FilePath {T(exe)} -WorkingDirectory {T(Environment.CurrentDirectory)}";

            Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(betik)),
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }
    }
}
