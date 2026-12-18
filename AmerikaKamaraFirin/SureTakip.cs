using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace AmerikaKamaraFirin
{
    /// <summary>
    /// Reçete ve adım için başlama saati, geçen ve kalan süre; reçete boyunca toplam duraklama süresi.
    /// Geçen süreler PLC'den gelir (HMI kapalıyken de sayılır). Saatleri PLC tutmadığı için HMI kaydeder
    /// ve SureDurumu.json'a yazar; program kapanıp açılınca kaldığı yerden devam eder.
    /// Saat kesin bilinemiyorsa (HMI o an kapalıydı) geçen süreden hesaplanır ve başına "~" konur.
    /// Fırın durunca (reçete bitti ya da sıfırlandı) çalışma CalismaKayitlari.csv'ye bir satır olarak yazılır.
    /// </summary>
    internal static class SureTakip
    {
        private class Durum
        {
            public DateTime? ReceteBaslama { get; set; }
            public bool ReceteTahmini { get; set; }
            public string ReceteAdi { get; set; } = "";
            public int AdimSayisi { get; set; }
            public int Adim { get; set; } = -1;
            public DateTime? AdimBaslama { get; set; }
            public bool AdimTahmini { get; set; }
            public DateTime? DuraklamaBaslama { get; set; }
            public DateTime? SonDuraklamaBaslama { get; set; }
            public bool DuraklamaTahmini { get; set; }
            public int ToplamDuraklamaSn { get; set; }
            public int DuraklamaSayisi { get; set; }
            public int SonToplam { get; set; }
            public int SonAdim { get; set; }
            public int MaxTc1 { get; set; }
            public int MaxTc2 { get; set; }
            public bool Tamamlandi { get; set; }
            public Recete? ReceteKopya { get; set; }
            public List<int> DuraklamaNoktalari { get; set; } = new();
        }

        /// <summary>Bir çalışmanın trend dosyası (Kayitlar\yyyy-MM-dd_HHmmss.json).</summary>
        public class TrendKaydi
        {
            public Recete? Recete { get; set; }
            public List<LiveDataPoint> Noktalar { get; set; } = new();
            public List<int> Duraklamalar { get; set; } = new();
        }

        /// <summary>Trend dosyaları: 5 yıldan eskiler ve toplam 100 MB'ı aşınca en eskiler silinir.</summary>
        private const long TrendSiniriBayt = 100L * 1024 * 1024;
        private static string TrendKlasoru => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Kayitlar");
        private static string TrendYolu(DateTime baslama) => Path.Combine(TrendKlasoru, baslama.ToString("yyyy-MM-dd_HHmmss") + ".json");

        /// <summary>Bu saniyeden kısa geçen süre, başlangıcın o an görüldüğü anlamına gelir.</summary>
        private const int KesinSinirSn = 5;
        private const string Bos = "--:--:--";

        private static string DosyaYolu => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SureDurumu.json");
        public static string KayitYolu => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CalismaKayitlari.csv");

        private static Durum durum = Yukle();
        private static bool ilkTik = true;
        private static DateTime? adimBekleme;
        private static bool durmusGoruldu;
        private static int sonAdimGecen = -1;
        private static DateTime sonKayit;

        public static bool Durduruldu => !Plc.r_firinDurum && Plc.r_total_elapsed_time == 0;
        public static bool Duraklamada => !Plc.r_firinDurum && Plc.r_total_elapsed_time > 0;

        /// <summary>Her UI tikinde (FirinKontrol.Tik) çağrılır. receteBitti: PLC reçete tamam bitini bu tikte bildirdi.</summary>
        public static void Guncelle(bool receteBitti)
        {
            if (!Plc.durumOkundu || !Globals.plcConnected) return;

            DateTime simdi = DateTime.Now;
            int toplam = Plc.r_total_elapsed_time, adimGecen = Plc.r_elapsedTime, adim = Plc.r_step;
            bool tamam = Plc.r_receteTamam || receteBitti;
            bool degisti = false;

            if (Durduruldu)
            {
                durmusGoruldu = true;
                if (durum.ReceteBaslama != null)
                {
                    durum.Tamamlandi |= tamam;
                    KayitYaz(ilkTik ? null : simdi); // HMI kapalıyken bittiyse bitiş saati bilinmez
                }
                if (durum.ReceteBaslama != null || durum.Adim != -1 || durum.DuraklamaSayisi > 0)
                {
                    durum = new Durum();
                    degisti = true;
                }
            }
            else
            {
                // Reçete sıfırlanıp hemen yeniden başladıysa (toplam süre geri gittiyse) önceki çalışma kapatılır.
                if (durum.ReceteBaslama != null && toplam + KesinSinirSn < durum.SonToplam)
                {
                    KayitYaz(simdi);
                    durum = new Durum();
                    degisti = true;
                }

                if (durum.ReceteBaslama == null)
                {
                    durum.ReceteBaslama = simdi.AddSeconds(-toplam);
                    // Fırının durmuş hali bu oturumda görüldüyse başlangıç anı kaçmamıştır.
                    durum.ReceteTahmini = toplam > KesinSinirSn && !durmusGoruldu;
                    durum.ReceteAdi = Globals.seciliRecete?.Adi ?? "";
                    durum.AdimSayisi = Globals.seciliRecete?.Adimlar?.Count ?? 0;
                    if (Globals.seciliRecete != null)
                        durum.ReceteKopya = JsonSerializer.Deserialize<Recete>(JsonSerializer.Serialize(Globals.seciliRecete));
                    degisti = true;
                }

                if (adim != durum.Adim)
                {
                    // Adım değişince PLC adım süresini ~2 sn sonra sıfırlar; sıfırlanınca kesin saat alınır.
                    // Geçişi canlı izlerken adım süresi önceki okumadan küçüldüyse sayaç sıfırlanmıştır: kesin.
                    bool sifirlandi = !ilkTik && sonAdimGecen >= 0 && adimGecen < sonAdimGecen;
                    if (adimGecen <= KesinSinirSn || sifirlandi)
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
                        durum.SonDuraklamaBaslama = simdi;
                        durum.DuraklamaTahmini = ilkTik;
                        durum.DuraklamaSayisi++;
                        durum.DuraklamaNoktalari.Add(toplam);
                        degisti = true;
                    }
                }
                else if (durum.DuraklamaBaslama is DateTime d)
                {
                    durum.ToplamDuraklamaSn += (int)(simdi - d).TotalSeconds;
                    durum.DuraklamaBaslama = null;
                    degisti = true;
                }

                sonAdimGecen = adimGecen;
                durum.SonToplam = toplam;
                durum.SonAdim = adim;
                durum.MaxTc1 = Math.Max(durum.MaxTc1, Plc.r_Tc1);
                durum.MaxTc2 = Math.Max(durum.MaxTc2, Plc.r_Tc2);
                if (tamam) durum.Tamamlandi = true;
            }

            ilkTik = false;
            if (degisti || (durum.ReceteBaslama != null && simdi - sonKayit > TimeSpan.FromSeconds(30)))
            {
                Kaydet();
                sonKayit = simdi;
            }
        }

        private static void AdimBaslat(int adim, DateTime baslama, bool tahmini)
        {
            durum.Adim = adim;
            durum.AdimBaslama = baslama;
            durum.AdimTahmini = tahmini;
            adimBekleme = null;
        }

        private static int DuraklamaToplamSn(DateTime simdi) =>
            durum.ToplamDuraklamaSn + (durum.DuraklamaBaslama is DateTime d ? (int)(simdi - d).TotalSeconds : 0);

        /// <summary>
        /// Sayfadaki süre tablosunu doldurur. Klasik ve modern ana sayfada aynı adlı elemanlar vardır:
        /// SureTablosu, DuraklamaSatiri, txtSureAdimEtiket, txtRecete*/txtAdim* (Baslama/Gecen/Kalan),
        /// txtDuraklamaEtiket/Baslama/Sure. renk(eleman, duraklamada): duraklama satırının rengini sayfa verir.
        /// </summary>
        public static void TabloyuDoldur(FrameworkElement sayfa, Visibility gizli, Action<DependencyObject, bool> renk)
        {
            void Yaz(string ad, string metin)
            {
                if (sayfa.FindName(ad) is TextBlock t && t.Text != metin) t.Text = metin;
                else if (sayfa.FindName(ad) is System.Windows.Documents.Run r && r.Text != metin) r.Text = metin;
            }

            var adimlar = Globals.seciliRecete?.Adimlar;
            int adim = Plc.r_step;
            bool receteVar = adimlar?.Count > 0;
            bool adimVar = receteVar && adim >= 0 && adim < adimlar!.Count;

            Yaz("txtCalisanRecete", Globals.seciliRecete?.Adi ?? "");
            Yaz("txtSureAdimEtiket", receteVar ? $"{Resources.sure_adim} {adim + 1}/{adimlar!.Count}" : Resources.sure_adim);

            Yaz("txtReceteBaslama", Saat(durum.ReceteBaslama, durum.ReceteTahmini));
            Yaz("txtReceteGecen", Sure(Plc.r_total_elapsed_time));
            Yaz("txtReceteKalan", receteVar ? Sure(adimlar!.Sum(a => a.SureDakika * 60) - Plc.r_total_elapsed_time) : Bos);

            Yaz("txtAdimBaslama", durum.Adim == adim ? Saat(durum.AdimBaslama, durum.AdimTahmini) : "--:--");
            Yaz("txtAdimGecen", Sure(Plc.r_elapsedTime));
            Yaz("txtAdimKalan", adimVar ? Sure(adimlar![adim].SureDakika * 60 - Plc.r_elapsedTime) : Bos);

            // Duraklama satırı ilk duraklamada gelir, fırın çalışmaya dönünce de toplam süreyle kalır; fırın durunca sıfırlanır.
            Yaz("txtDuraklamaBaslama", Saat(durum.SonDuraklamaBaslama, durum.DuraklamaTahmini && durum.DuraklamaBaslama != null));
            Yaz("txtDuraklamaSure", Sure(DuraklamaToplamSn(DateTime.Now)));
            foreach (string ad in new[] { "txtDuraklamaEtiket", "txtDuraklamaBaslama", "txtDuraklamaSure" })
                if (sayfa.FindName(ad) is DependencyObject o) renk(o, Duraklamada);

            if (sayfa.FindName("SureTablosu") is UIElement tablo)
                tablo.Visibility = Durduruldu ? gizli : Visibility.Visible;
            if (sayfa.FindName("DuraklamaSatiri") is UIElement satir)
                satir.Visibility = !Durduruldu && durum.DuraklamaSayisi > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>TextBlock ya da Run (metin içi parça) için tema renk anahtarı.</summary>
        public static void RenkAnahtari(DependencyObject o, string anahtar)
        {
            if (o is FrameworkElement fe) fe.SetResourceReference(TextBlock.ForegroundProperty, anahtar);
            else if (o is FrameworkContentElement fc) fc.SetResourceReference(TextBlock.ForegroundProperty, anahtar);
        }

        public static string Ad(DependencyObject o) => o is FrameworkElement fe ? fe.Name : (o as FrameworkContentElement)?.Name ?? "";

        private static string Saat(DateTime? t, bool tahmini) =>
            t is DateTime s ? (tahmini ? "~" : "") + s.ToString("HH:mm") : "--:--";

        /// <summary>Saat:dakika:saniye; 24 saati geçince saat 24, 25... diye devam eder.</summary>
        public static string Sure(int saniye)
        {
            if (saniye < 0) saniye = 0;
            return $"{saniye / 3600:D2}:{saniye / 60 % 60:D2}:{saniye % 60:D2}";
        }

        private static string SaatDk(int saniye)
        {
            if (saniye < 0) saniye = 0;
            return $"{saniye / 3600:D2}:{saniye / 60 % 60:D2}";
        }

        // ---- Çalışma kayıtları ----

        private const string KayitBasligi = "Baslama;Bitis;BaslamaTahmini;Recete;Adim;AdimSayisi;CalismaSn;DuraklamaSn;DuraklamaSayisi;MaxTc1;MaxTc2;Sonuc";

        private static void KayitYaz(DateTime? bitis)
        {
            if (durum.ReceteBaslama is not DateTime baslama) return;

            int duraklama = durum.ToplamDuraklamaSn +
                (durum.DuraklamaBaslama is DateTime d && bitis is DateTime b ? (int)(b - d).TotalSeconds : 0);
            int adimSayisi = durum.AdimSayisi;
            int yapilan = durum.Tamamlandi ? adimSayisi : Math.Min(durum.SonAdim + 1, Math.Max(adimSayisi, 1));
            string recete = durum.ReceteAdi.Replace(";", ",").Replace("\r", " ").Replace("\n", " ");

            string satir = string.Join(";",
                baslama.ToString("yyyy-MM-dd HH:mm:ss"),
                bitis?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",
                durum.ReceteTahmini ? "1" : "0",
                recete, yapilan, adimSayisi, durum.SonToplam, duraklama, durum.DuraklamaSayisi,
                durum.MaxTc1, durum.MaxTc2, durum.Tamamlandi ? "T" : "K");
            try
            {
                bool yeni = !File.Exists(KayitYolu);
                // UTF-8 BOM: Excel Türkçe karakterleri doğru açar.
                using var yazici = new StreamWriter(KayitYolu, true, new UTF8Encoding(yeni));
                if (yeni) yazici.WriteLine(KayitBasligi);
                yazici.WriteLine(satir);
            }
            catch (Exception ex)
            {
                Globals.UpdateStatus($"CalismaKayitlari.csv: {ex.Message}", true);
            }
            TrendYaz(baslama);
        }

        private static void TrendYaz(DateTime baslama)
        {
            try
            {
                // Çalışmanın noktaları: PLC döngüsü yeni çalışma başlarken listeyi silip SonCalismaVerisi'ne taşır.
                var canli = Globals.LiveDataList.ToList();
                var noktalar = canli.Count > 0 && canli[^1].Time >= durum.SonToplam - 120 ? canli : Globals.SonCalismaVerisi.ToList();
                var kayit = new TrendKaydi { Recete = durum.ReceteKopya, Noktalar = noktalar, Duraklamalar = durum.DuraklamaNoktalari };
                Directory.CreateDirectory(TrendKlasoru);
                File.WriteAllText(TrendYolu(baslama), JsonSerializer.Serialize(kayit));
                TrendTemizle();
            }
            catch { } // trend yazılamazsa kayıt satırı yine durur
        }

        private static void TrendTemizle()
        {
            var dosyalar = new DirectoryInfo(TrendKlasoru).GetFiles("*.json").OrderBy(f => f.Name).ToList(); // ad = başlama zamanı
            long toplamBayt = dosyalar.Sum(f => f.Length);
            DateTime sinir = DateTime.Now.AddYears(-5);
            foreach (var f in dosyalar)
            {
                bool eski = DateTime.TryParseExact(Path.GetFileNameWithoutExtension(f.Name), "yyyy-MM-dd_HHmmss",
                    System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var t) && t < sinir;
                if (!eski && toplamBayt <= TrendSiniriBayt) break;
                try { toplamBayt -= f.Length; f.Delete(); } catch { }
            }
        }

        public static TrendKaydi? TrendOku(string yol)
        {
            try { return File.Exists(yol) ? JsonSerializer.Deserialize<TrendKaydi>(File.ReadAllText(yol)) : null; }
            catch { return null; }
        }

        public sealed record CalismaKaydi(string Tarih, string Saatler, string Recete, string Adim,
            string Calisma, string Duraklama, string MaxSicaklik, string Sonuc, bool Tamamlandi, string TrendYolu);

        /// <summary>En yeni başta, en fazla 1000 çalışma.</summary>
        public static List<CalismaKaydi> KayitlariOku()
        {
            var liste = new List<CalismaKaydi>();
            if (!File.Exists(KayitYolu)) return liste;
            string[] satirlar;
            try { satirlar = File.ReadAllLines(KayitYolu, Encoding.UTF8); }
            catch { return liste; }

            for (int i = satirlar.Length - 1; i >= 1 && liste.Count < 1000; i--)
            {
                string[] p = satirlar[i].Split(';');
                if (p.Length < 12 || !DateTime.TryParse(p[0], out var bas)) continue;
                bool bitisVar = DateTime.TryParse(p[1], out var bit);
                string tahmin = p[2] == "1" ? "~" : "";
                int.TryParse(p[6], out int calisma);
                int.TryParse(p[7], out int duraklama);
                int.TryParse(p[8], out int durSayi);
                bool tamam = p[11] == "T";
                liste.Add(new CalismaKaydi(
                    bas.ToString("dd.MM.yyyy"),
                    $"{tahmin}{bas:HH:mm} - {(bitisVar ? bit.ToString("HH:mm") + (bit.Date > bas.Date ? $" (+{(bit.Date - bas.Date).Days})" : "") : "?")}",
                    p[3],
                    $"{p[4]}/{p[5]}",
                    SaatDk(calisma),
                    durSayi > 0 ? $"{SaatDk(duraklama)} ({durSayi})" : "-",
                    $"{p[9]} / {p[10]}",
                    tamam ? Resources.kayit_tamamlandi : Resources.kayit_kesildi,
                    tamam,
                    TrendYolu(bas)));
            }
            return liste;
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
