---
model: opus
max_turns: 35
---
# T16 Bilinen HMI hatalarını düzelt (iki tema için ortak)

`docs/AUDIT.md` içindeki 4 hata. Bu görev ÇALIŞAN MAKİNENİN davranışını bilerek değiştirir, başka hiçbir şeye dokunma.
Oku: `FirinKontrol.cs`, `Plc.cs`, `Globals.cs`, iki ana pencere ve iki ana sayfanın `.cs` dosyaları, reçete düzenleme ekranları, ayar ekranları.

## Yap
1. `FirinKontrol` çağrıları sayfadan pencerelerin `UItimerTick` metoduna taşınır; hangi sayfa açık olursa olsun çalışır. "Reçete tamamlandı" mesajı da oradan, bir kez.
2. Aktif reçete: KAYDET ile seçilen reçetenin TAM KOPYASI `AktifRecete.json` dosyasına yazılır (önce geçici dosya, sonra değiştir). Açılışta yüklenir. Fırın çalışırken veya duraklatılmışken (`r_firinDurum || r_total_elapsed_time > 0`) sayfa açmak, reçete eklemek/silmek/düzenlemek `Globals.seciliRecete`'yi değiştirmez. Listede seçim sıra numarasıyla değil adla bulunur. Dosya yoksa bugünkü davranış.
3. DB3.DBD38'e sabit 10 yerine `TempFark` ayarı yazılır.
4. Adım süresi en az 1 dk (giriş sınırı ve kayıtta denetim). `TempFark` girişi 5-200. `AdimYukle`: reçete yoksa, `r_step` aralık dışındaysa veya süre 1 dk altındaysa PLC'ye YAZMA, alarm listesine bir kez açıklayıcı hata ekle.

## Kabul
- DB adresleri ve PLC projesi değişmedi.
- Sonuçta sahada denenecekler listesi: adım geçişi Ayarlar sayfası açıkken, pişirim ortasında program kapat/aç, duraklat/devam. Hepsi 'donanimda dogrulanmadi'.

## Verify
`dotnet build AmerikaKamaraFirin.sln -v q --nologo`
`dotnet run --project tools/Screenshots -c Release -- docs/screenshots`

## Sonuç
- FirinKontrol.Tik() iki ana pencerenin UItimerTick'inden çağrılır (ayar senkronu, reçete bitti, adım yükleme).
- Aktif reçete `AktifRecete.json` (program klasörü). Durum PLC'den okunmadan, çalışırken ve duraklatılmışken değişmez.
- DB38 = TempFark (5-200'e sınırlı). Adım süresi en az 1 dk; geçersiz adımda PLC'ye yazılmaz, alarm bir kez.
- r_step = adım sayısı PLC'nin normal bitişidir (Main bloğu): yazılmaz, alarm verilmez.

Sahada denenecekler (hepsi donanimda dogrulanmadi):
- Adım geçişi Ayarlar sayfası açıkken
- Pişirim ortasında programı kapat/aç
- Duraklat/devam
- Reçete sonunda "tamamlandı" mesajı bir kez, sahte alarm yok
- Süresi/adımı geçersiz reçetede alarm

Build/Test: build 0 hata; PLC'siz geçici test programıyla 17 kontrol geçti.
