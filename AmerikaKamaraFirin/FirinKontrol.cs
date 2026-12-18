using AmerikaKamaraFirin.View;
using Sharp7;
using System.IO;
using System.Text.Json;
using System.Windows.Controls;
using Resources = AmerikaKamaraFirin.Resources;

namespace AmerikaKamaraFirin
{
    /// <summary>
    /// Klasik ve modern arayüzün ortak kullandığı PLC işlemleri.
    /// </summary>
    internal static class FirinKontrol
    {
        private static bool receteBittiBildirildi;
        private static bool adimHatasiBildirildi;

        private static string AktifReceteYolu => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AktifRecete.json");

        /// <summary>Fırın çalışıyor/duraklatılmış ya da durumu henüz PLC'den okunmadı: aktif reçete değiştirilmez.</summary>
        private static bool Mesgul => !Plc.durumOkundu || TemaServisi.Kilitli;

        /// <summary>
        /// Ana pencerenin her UI tikinde, hangi sayfa açık olursa olsun çağrılır.
        /// Reçete yeni tamamlandıysa bir kez true döner.
        /// </summary>
        public static bool Tik()
        {
            bool receteBitti = AyarSenkronVeReceteBitti();
            AktifReceteTazele();
            AdimYukle();
            SureTakip.Guncelle(receteBitti);
            return receteBitti;
        }

        /// <summary>Açılışta, KAYDET ile saklanan reçete kopyasını yükler.</summary>
        public static void AktifReceteYukle()
        {
            if (!File.Exists(AktifReceteYolu)) return;
            try
            {
                var recete = JsonSerializer.Deserialize<Recete>(File.ReadAllText(AktifReceteYolu));
                if (recete?.Adimlar?.Count > 0) Globals.seciliRecete = recete;
            }
            catch (Exception ex)
            {
                Globals.UpdateStatus($"{Resources.recete_okunurken_hata_olustu}: {ex.Message}", true);
            }
        }

        /// <summary>Listede seçili reçete henüz aktif değil (KAYDET'e basılmadı).</summary>
        public static bool KayitBekliyor(object? secili) => secili is Recete r && r.Adi != Globals.seciliRecete?.Adi;

        /// <summary>KAYDET: reçetenin tam kopyasını aktif yapar ve dosyaya yazar.</summary>
        public static void AktifReceteSec(Recete? recete)
        {
            if (recete == null) return;
            string json = JsonSerializer.Serialize(recete);
            Globals.seciliRecete = JsonSerializer.Deserialize<Recete>(json)!;
            try
            {
                File.WriteAllText(AktifReceteYolu + ".tmp", json);
                File.Move(AktifReceteYolu + ".tmp", AktifReceteYolu, true);
            }
            catch (Exception ex)
            {
                Globals.UpdateStatus($"AktifRecete.json: {ex.Message}", true);
            }
        }

        /// <summary>
        /// Ana sayfa açılırken listedeki seçimi ada göre yapar. Fırın durmuşken listedeki güncel hali aktif olur;
        /// çalışırken veya duraklatılmışken aktif reçete değişmez.
        /// </summary>
        public static void SayfaReceteSecimi(ComboBox liste)
        {
            var aktif = Globals.seciliRecete;
            var ayni = liste.Items.OfType<Recete>().FirstOrDefault(r => r.Adi == aktif?.Adi);

            if (aktif != null && ayni != null)
            {
                liste.SelectedItem = ayni;
                if (!Mesgul) Uygula(ayni);
                return;
            }

            if (aktif != null && Mesgul)
            {
                liste.Items.Add(aktif); // silinmiş veya adı değişmiş olsa da çalışan reçete görünür
                liste.SelectedItem = aktif;
                return;
            }

            // Aktif reçete yok ya da fırın dururken silinmiş: sıra numarasıyla seçim.
            if (liste.Items.Count > 0)
                liste.SelectedIndex = Globals.comboIndex >= 0 && Globals.comboIndex < liste.Items.Count ? Globals.comboIndex : 0;

            if (liste.SelectedItem is Recete secilen)
            {
                if (aktif == null) Globals.seciliRecete = secilen;
                else Uygula(secilen);
            }
            else if (!Mesgul)
            {
                Globals.seciliRecete = null;
                try { File.Delete(AktifReceteYolu); } catch { }
            }
        }

        private static void Uygula(Recete recete)
        {
            // Kayıt dosyası yoksa (henüz KAYDET yapılmadı) yalnız bellekte tutulur.
            if (File.Exists(AktifReceteYolu)) AktifReceteSec(recete);
            else Globals.seciliRecete = recete;
        }

        /// <summary>Fırın dururken aktif reçete düzenlendiyse, sayfa açılmadan da yeni değerler kullanılır.</summary>
        private static void AktifReceteTazele()
        {
            var aktif = Globals.seciliRecete;
            if (Mesgul || aktif == null || !File.Exists(AktifReceteYolu)) return;

            string yol = Path.Combine(MainPage.RecipesFolder, Globals.RemoveTurkishAndSpecialChars(aktif.Adi) + ".json");
            try
            {
                if (!File.Exists(yol)) return;
                var disk = JsonSerializer.Deserialize<Recete>(File.ReadAllText(yol));
                if (disk?.Adi == aktif.Adi && JsonSerializer.Serialize(disk) != JsonSerializer.Serialize(aktif))
                    AktifReceteSec(disk);
            }
            catch { } // dosya o an yazılıyor olabilir; sonraki tikte yeniden denenir
        }

        /// <summary>PLC'ye yazılacak TC fark eşiği; 1 ve altı PLC haberleşme döngüsünü durdurur.</summary>
        private static int TempFarkAyari => Math.Clamp(MainPage.GetSetting("TempFark"), 5, 200);

        private const int MaxSicaklikPayi = 50;
        private static int maxSicaklik;
        private static DateTime maxSicaklikZamani;

        /// <summary>
        /// Aşırı sıcaklık sınırı: kayıtlı bütün reçetelerin ve aktif reçetenin en yüksek hedefi + 50.
        /// Dosyalar 5 saniyede bir okunur. Hiç reçete yoksa 0 döner ve PLC'ye yazılmaz.
        /// </summary>
        private static int MaxSicaklikSiniri()
        {
            if (DateTime.UtcNow - maxSicaklikZamani < TimeSpan.FromSeconds(5)) return maxSicaklik;
            maxSicaklikZamani = DateTime.UtcNow;

            int enYuksek = EnYuksekHedef(Globals.seciliRecete);
            bool okunamadi = false;
            try
            {
                if (Directory.Exists(MainPage.RecipesFolder))
                {
                    foreach (string dosya in Directory.GetFiles(MainPage.RecipesFolder, "*.json"))
                    {
                        try { enYuksek = Math.Max(enYuksek, EnYuksekHedef(JsonSerializer.Deserialize<Recete>(File.ReadAllText(dosya)))); }
                        catch { okunamadi = true; }
                    }
                }
            }
            catch { okunamadi = true; }

            int yeni = enYuksek > 0 ? enYuksek + MaxSicaklikPayi : 0;
            // Dosya o an yazılıyor olabilir: eksik okumayla sınır düşürülmez.
            maxSicaklik = okunamadi ? Math.Max(yeni, maxSicaklik) : yeni;
            return maxSicaklik;
        }

        private static int EnYuksekHedef(Recete? recete) =>
            recete?.Adimlar?.Select(a => Math.Max(a.HedefSicaklik1, a.HedefSicaklik2)).DefaultIfEmpty(0).Max() ?? 0;

        /// <summary>
        /// MainPage.TimerAction başındaki ayar senkronu + reçete tamam bitinin temizlenmesi.
        /// Reçete tamamlandıysa bir kez true döner.
        /// </summary>
        private static bool AyarSenkronVeReceteBitti()
        {
            bool receteBitti = false;

            if (Plc.plcokundu)
            {

                int frek = MainPage.GetSetting("Frekans");
                int mtemp = MainPage.GetSetting("MinTemp");
                int tfark = TempFarkAyari;
                int maxSic = MaxSicaklikSiniri();
                bool degisti = false;
                if (Plc.plcyazokundu)
                {
                    if (Plc.w_surucuFrekans != frek) degisti = true;
                    if (Plc.w_tcfarkhata != tfark) degisti = true;
                    if (Plc.w_minTemp != mtemp) degisti = true;
                    if (maxSic > 0 && Plc.w_Group1Current != maxSic) degisti = true;
                    if (degisti)
                    {
                        Array.Copy(Plc.writereadBuffer, Plc.writeBuffer, Plc.writereadBuffer.Length);
                        Plc.plcoku = false;
                        S7.SetDIntAt(Plc.writeBuffer, 38, tfark);
                        S7.SetWordAt(Plc.writeBuffer, 48, (ushort)frek);
                        S7.SetDIntAt(Plc.writeBuffer, 52, mtemp);
                        if (maxSic > 0) S7.SetDIntAt(Plc.writeBuffer, 14, maxSic); // DB3 Group1Current = aşırı sıcaklık sınırı
                        Plc.plcyaz = true;
                    }
                }


                if (Plc.r_receteTamam && Plc.plcyazokundu)
                {

                    Array.Copy(Plc.writereadBuffer, Plc.writeBuffer, Plc.writereadBuffer.Length);
                    Plc.plcoku = false;


                    S7.SetBitAt(Plc.writeBuffer, 42, 5, false);

                    Plc.plcyaz = true;
                    receteBitti = !receteBittiBildirildi;
                    receteBittiBildirildi = true;
                }
                else if (!Plc.r_receteTamam)
                {
                    receteBittiBildirildi = false;
                }
            }

            return receteBitti;
        }

        /// <summary>
        /// Seçili reçetenin aktif adımını PLC istediğinde yükler. Geçersiz veride PLC'ye yazmaz.
        /// </summary>
        private static void AdimYukle()
        {
            if (Plc.durumOkundu && !Plc.r_veriGeldi && !Plc.plcyaz && Plc.plcyazokundu)
            {
                var adimlar = Globals.seciliRecete?.Adimlar;
                int step = Plc.r_step;

                // PLC son adımdan sonra r_step = adım sayısı yapıp reçeteyi bitirir.
                if (adimlar?.Count > 0 && step == adimlar.Count) return;

                string? hata =
                    adimlar == null || adimlar.Count == 0 ? Resources.m_adimReceteYok :
                    step < 0 || step >= adimlar.Count ? Resources.m_adimAralikDisi :
                    adimlar[step].SureDakika < 1 ? Resources.m_adimSuresiEnAz : null;

                if (hata != null)
                {
                    if (!adimHatasiBildirildi) Globals.UpdateStatus(hata, true);
                    adimHatasiBildirildi = true;
                    return;
                }
                adimHatasiBildirildi = false;

                Array.Copy(Plc.writereadBuffer, Plc.writeBuffer, Plc.writereadBuffer.Length);
                Plc.plcoku = false;

                Plc.w_setTemp1 = Globals.seciliRecete.Adimlar[Plc.r_step].HedefSicaklik1;
                Plc.w_setTemp2 = Globals.seciliRecete.Adimlar[Plc.r_step].HedefSicaklik2;
                Plc.w_setTime = Globals.seciliRecete.Adimlar[Plc.r_step].SureDakika * 60;
                Plc.w_damper1 = Globals.seciliRecete.Adimlar[Plc.r_step].BacaAciklik1;
                Plc.w_damper3 = Globals.seciliRecete.Adimlar[Plc.r_step].BacaAciklik2;
                Plc.w_adimSayisi = Globals.seciliRecete.Adimlar.Count();

                S7.SetDIntAt(Plc.writeBuffer, 2, Plc.w_setTemp1);
                S7.SetDIntAt(Plc.writeBuffer, 6, Plc.w_setTime);
                S7.SetDIntAt(Plc.writeBuffer, 10, Plc.w_setTemp2);
                S7.SetDIntAt(Plc.writeBuffer, 22, Plc.w_damper1);
                S7.SetDIntAt(Plc.writeBuffer, 26, Plc.w_damper3);
                S7.SetBitAt(Plc.writeBuffer, 42, 2, true);
                S7.SetBitAt(Plc.writeBuffer, 42, 3, true);
                S7.SetDIntAt(Plc.writeBuffer, 38, TempFarkAyari);
                S7.SetDIntAt(Plc.writeBuffer, 64, Plc.w_adimSayisi);

                Plc.plcyaz = true;

            }
        }

        // ---- Modern arayüz komutları (klasik ekran karşılıklarıyla bit bit aynı) ----

        /// <summary>
        /// Kapı komutu, DB byte 0. Klasik MainPage ok butonları:
        /// sol aşağı 2/3, sol yukarı 3/2, sol aç 1/0, sol kapat 0/1,
        /// sağ aşağı 6/7, sağ yukarı 7/6, sağ aç 5/4, sağ kapat 4/5 (setBit/clearBit).
        /// </summary>
        public static void KapiKomut(int setBit, int clearBit)
        {
            Array.Copy(Plc.writereadBuffer, Plc.writeBuffer, Plc.writereadBuffer.Length);
            Plc.plcoku = false;

            S7.SetBitAt(Plc.writeBuffer, 0, clearBit, false);
            S7.SetBitAt(Plc.writeBuffer, 0, setBit, true);

            Plc.plcyaz = true;
        }

        /// <summary>
        /// Damper açıklığı: no=1 → DInt 30 ("Damper1"), no=2 → DInt 34 ("Damper2"). Ayar dosyasına da kaydeder.
        /// </summary>
        public static void DamperYaz(int no, int deger)
        {
            string damper;
            int plcByte;
            if (no == 1) { damper = "Damper1"; plcByte = 30; }
            else if (no == 2) { damper = "Damper2"; plcByte = 34; }
            else throw new ArgumentOutOfRangeException(nameof(no));

            Array.Copy(Plc.writereadBuffer, Plc.writeBuffer, Plc.writereadBuffer.Length);
            Plc.plcoku = false;

            MainPage.SetSetting(damper, deger);

            S7.SetDIntAt(Plc.writeBuffer, plcByte, deger);

            Plc.plcyaz = true;
        }

        /// <summary>Siren susturma: byte 50 bit 1 (MainWindow.btn_siren_Click).</summary>
        public static void SirenSustur()
        {
            Array.Copy(Plc.writereadBuffer, Plc.writeBuffer, Plc.writereadBuffer.Length);
            Plc.plcoku = false;

            S7.SetBitAt(Plc.writeBuffer, 50, 1, true);

            Plc.plcyaz = true;
        }

        /// <summary>Hata reset: byte 42 bit 4 (Alarms.ResetAlarm_Click). HataIcerigi temizliği sayfaya aittir.</summary>
        public static void HataReset()
        {
            Array.Copy(Plc.writereadBuffer, Plc.writeBuffer, Plc.writereadBuffer.Length);
            Plc.plcoku = false;

            S7.SetBitAt(Plc.writeBuffer, 42, 4, true);

            Plc.plcyaz = true;
        }

        /// <summary>Sürücü frekansı (pompa hızı): Word 48, "Frekans" (Settings.txb_frekans_TextChanged).</summary>
        public static void PompaHiziYaz(ushort deger)
        {
            Array.Copy(Plc.writereadBuffer, Plc.writeBuffer, Plc.writereadBuffer.Length);
            Plc.plcoku = false;

            S7.SetWordAt(Plc.writeBuffer, 48, deger);

            MainPage.SetSetting("Frekans", deger);

            Plc.plcyaz = true;
        }

        /// <summary>Min sıcaklık: DInt 52, "MinTemp" (Settings.txb_minTemp_TextChanged).</summary>
        public static void MinTempYaz(ushort deger)
        {
            Array.Copy(Plc.writereadBuffer, Plc.writeBuffer, Plc.writereadBuffer.Length);
            Plc.plcoku = false;

            S7.SetDIntAt(Plc.writeBuffer, 52, deger);

            MainPage.SetSetting("MinTemp", deger);

            Plc.plcyaz = true;
        }

        /// <summary>TC fark hata eşiği: DInt 38, "TempFark" (Settings.txb_tempFark_TextChanged).</summary>
        public static void TempFarkYaz(ushort deger)
        {
            Array.Copy(Plc.writereadBuffer, Plc.writeBuffer, Plc.writereadBuffer.Length);
            Plc.plcoku = false;

            S7.SetDIntAt(Plc.writeBuffer, 38, deger);

            MainPage.SetSetting("TempFark", deger);

            Plc.plcyaz = true;
        }
    }
}
