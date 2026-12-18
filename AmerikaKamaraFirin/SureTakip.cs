using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace AmerikaKamaraFirin
{
    /// <summary>
    /// Reçete ve adım için başlama saati, geçen ve kalan süre; duraklamada duraklama saati ve süresi.
    /// Geçen süreler PLC'den gelir (HMI kapalıyken de sayılır). Saatleri PLC tutmadığı için HMI kaydeder
    /// ve SureDurumu.json'a yazar; program kapanıp açılınca kaldığı yerden devam eder.
    /// Saat kesin bilinemiyorsa (HMI o an kapalıydı) geçen süreden hesaplanır ve başına "~" konur.
    /// </summary>
    internal static class SureTakip
    {
        private class Durum
        {
            public DateTime? ReceteBaslama { get; set; }
            public bool ReceteTahmini { get; set; }
            public int Adim { get; set; } = -1;
            public DateTime? AdimBaslama { get; set; }
            public bool AdimTahmini { get; set; }
            public DateTime? DuraklamaBaslama { get; set; }
            public bool DuraklamaTahmini { get; set; }
        }

        /// <summary>Bu saniyeden kısa geçen süre, başlangıcın o an görüldüğü anlamına gelir.</summary>
        private const int KesinSinirSn = 5;
        private const string Bos = "--:--:--";

        private static string DosyaYolu => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SureDurumu.json");
        private static Durum durum = Yukle();
        private static bool ilkTik = true;
        private static DateTime? adimBekleme;
        private static int sonToplam = -1;

        public static bool Durduruldu => !Plc.r_firinDurum && Plc.r_total_elapsed_time == 0;
        public static bool Duraklamada => !Plc.r_firinDurum && Plc.r_total_elapsed_time > 0;

        /// <summary>Her UI tikinde (FirinKontrol.Tik) çağrılır.</summary>
        public static void Guncelle()
        {
            if (!Plc.durumOkundu || !Globals.plcConnected) return;

            DateTime simdi = DateTime.Now;
            int toplam = Plc.r_total_elapsed_time, adimGecen = Plc.r_elapsedTime, adim = Plc.r_step;
            bool degisti = false;

            if (Durduruldu)
            {
                if (durum.ReceteBaslama != null || durum.Adim != -1 || durum.DuraklamaBaslama != null)
                {
                    durum = new Durum();
                    degisti = true;
                }
            }
            else
            {
                // Reçete sıfırlanıp hemen yeniden başladıysa (toplam süre geri gittiyse) eski kayıt atılır.
                if (sonToplam >= 0 && toplam + KesinSinirSn < sonToplam)
                {
                    durum = new Durum();
                    degisti = true;
                }

                if (durum.ReceteBaslama == null)
                {
                    durum.ReceteBaslama = simdi.AddSeconds(-toplam);
                    durum.ReceteTahmini = toplam > KesinSinirSn;
                    degisti = true;
                }

                if (adim != durum.Adim)
                {
                    // Adım değişince PLC adım süresini ~2 sn sonra sıfırlar; sıfırlanınca kesin saat alınır.
                    if (adimGecen <= KesinSinirSn)
                    {
                        AdimBaslat(adim, simdi.AddSeconds(-adimGecen), false);
                        degisti = true;
                    }
                    else if (ilkTik || durum.Adim == -1 || (adimBekleme is DateTime b && simdi - b > TimeSpan.FromSeconds(15)))
                    {
                        AdimBaslat(adim, simdi.AddSeconds(-adimGecen), true);
                        degisti = true;
                    }
                    else
                    {
                        adimBekleme ??= simdi;
                    }
                }

                if (Duraklamada)
                {
                    if (durum.DuraklamaBaslama == null)
                    {
                        durum.DuraklamaBaslama = simdi;
                        durum.DuraklamaTahmini = ilkTik;
                        degisti = true;
                    }
                }
                else if (durum.DuraklamaBaslama != null)
                {
                    durum.DuraklamaBaslama = null;
                    degisti = true;
                }
            }

            sonToplam = toplam;
            ilkTik = false;
            if (degisti) Kaydet();
        }

        private static void AdimBaslat(int adim, DateTime baslama, bool tahmini)
        {
            durum.Adim = adim;
            durum.AdimBaslama = baslama;
            durum.AdimTahmini = tahmini;
            adimBekleme = null;
        }

        /// <summary>
        /// Sayfadaki süre tablosunu doldurur. Klasik ve modern ana sayfada aynı adlı elemanlar vardır:
        /// SureTablosu, DuraklamaSatiri, txtSureAdimEtiket, txtRecete*/txtAdim* (Baslama/Gecen/Kalan), txtDuraklamaBaslama/Sure.
        /// </summary>
        public static void TabloyuDoldur(FrameworkElement sayfa, Visibility gizli)
        {
            void Yaz(string ad, string metin)
            {
                if (sayfa.FindName(ad) is TextBlock t && t.Text != metin) t.Text = metin;
            }

            var adimlar = Globals.seciliRecete?.Adimlar;
            int adim = Plc.r_step;
            bool receteVar = adimlar?.Count > 0;
            bool adimVar = receteVar && adim >= 0 && adim < adimlar!.Count;

            Yaz("txtSureAdimEtiket", receteVar ? $"{Resources.sure_adim} {adim + 1}/{adimlar!.Count}" : Resources.sure_adim);

            Yaz("txtReceteBaslama", Saat(durum.ReceteBaslama, durum.ReceteTahmini));
            Yaz("txtReceteGecen", Sure(Plc.r_total_elapsed_time));
            Yaz("txtReceteKalan", receteVar ? Sure(adimlar!.Sum(a => a.SureDakika * 60) - Plc.r_total_elapsed_time) : Bos);

            Yaz("txtAdimBaslama", durum.Adim == adim ? Saat(durum.AdimBaslama, durum.AdimTahmini) : "--:--");
            Yaz("txtAdimGecen", Sure(Plc.r_elapsedTime));
            Yaz("txtAdimKalan", adimVar ? Sure(adimlar![adim].SureDakika * 60 - Plc.r_elapsedTime) : Bos);

            Yaz("txtDuraklamaBaslama", Saat(durum.DuraklamaBaslama, durum.DuraklamaTahmini));
            Yaz("txtDuraklamaSure", durum.DuraklamaBaslama is DateTime d ? Sure((int)(DateTime.Now - d).TotalSeconds) : Bos);

            if (sayfa.FindName("SureTablosu") is UIElement tablo)
                tablo.Visibility = Durduruldu ? gizli : Visibility.Visible;
            if (sayfa.FindName("DuraklamaSatiri") is UIElement satir)
                satir.Visibility = Duraklamada ? Visibility.Visible : Visibility.Collapsed;
        }

        private static string Saat(DateTime? t, bool tahmini) =>
            t is DateTime s ? (tahmini ? "~" : "") + s.ToString("HH:mm") : "--:--";

        /// <summary>Saat:dakika:saniye; 24 saati geçince saat 24, 25... diye devam eder.</summary>
        private static string Sure(int saniye)
        {
            if (saniye < 0) saniye = 0;
            return $"{saniye / 3600:D2}:{saniye / 60 % 60:D2}:{saniye % 60:D2}";
        }

        private static Durum Yukle()
        {
            try
            {
                if (File.Exists(DosyaYolu))
                    return JsonSerializer.Deserialize<Durum>(File.ReadAllText(DosyaYolu)) ?? new Durum();
            }
            catch { }
            return new Durum();
        }

        private static void Kaydet()
        {
            try
            {
                File.WriteAllText(DosyaYolu + ".tmp", JsonSerializer.Serialize(durum));
                File.Move(DosyaYolu + ".tmp", DosyaYolu, true);
            }
            catch { } // yazılamazsa bellekteki değerlerle devam edilir
        }
    }
}
