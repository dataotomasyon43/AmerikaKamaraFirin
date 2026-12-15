using AmerikaKamaraFirin.View;
using Sharp7;

namespace AmerikaKamaraFirin
{
    /// <summary>
    /// Klasik ve modern arayüzün ortak kullandığı PLC işlemleri.
    /// Gövdeler klasik ekranlardaki karşılıklarından birebir taşınmıştır (davranış aynı).
    /// </summary>
    internal static class FirinKontrol
    {
        /// <summary>
        /// MainPage.TimerAction başındaki ayar senkronu + reçete tamam bitinin temizlenmesi.
        /// Reçete tamamlandıysa true döner; mesajı çağıran sayfa gösterir.
        /// </summary>
        public static bool AyarSenkronVeReceteBitti()
        {
            bool receteBitti = false;

            if (Plc.plcokundu)
            {

                int frek = MainPage.GetSetting("Frekans");
                int mtemp = MainPage.GetSetting("MinTemp");
                int tfark = MainPage.GetSetting("TempFark");
                bool degisti = false;
                if (Plc.plcyazokundu)
                {
                    if (Plc.w_surucuFrekans != frek) degisti = true;
                    if (Plc.w_tcfarkhata != tfark) degisti = true;
                    if (Plc.w_minTemp != mtemp) degisti = true;
                    if (degisti)
                    {
                        Array.Copy(Plc.writereadBuffer, Plc.writeBuffer, Plc.writereadBuffer.Length);
                        Plc.plcoku = false;
                        S7.SetDIntAt(Plc.writeBuffer, 38, tfark);
                        S7.SetWordAt(Plc.writeBuffer, 48, (ushort)frek);
                        S7.SetDIntAt(Plc.writeBuffer, 52, mtemp);
                        Plc.plcyaz = true;
                    }
                }


                if (Plc.r_receteTamam && Plc.plcyazokundu)
                {

                    Array.Copy(Plc.writereadBuffer, Plc.writeBuffer, Plc.writereadBuffer.Length);
                    Plc.plcoku = false;


                    S7.SetBitAt(Plc.writeBuffer, 42, 5, false);

                    Plc.plcyaz = true;
                    receteBitti = true;
                }
            }

            return receteBitti;
        }

        /// <summary>
        /// Seçili reçetenin aktif adımını PLC'ye yükler (MainPage.TimerAction'dan aynen taşındı).
        /// </summary>
        public static void AdimYukle()
        {
            if (!Plc.r_veriGeldi && !Plc.plcyaz && Plc.plcyazokundu)
            {

                Array.Copy(Plc.writereadBuffer, Plc.writeBuffer, Plc.writereadBuffer.Length);
                Plc.plcoku = false;

                if (Plc.r_step < 0) Plc.r_step = 0;
                if (Plc.r_step > 100) Plc.r_step = 0;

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
                S7.SetDIntAt(Plc.writeBuffer, 38, 10);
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
