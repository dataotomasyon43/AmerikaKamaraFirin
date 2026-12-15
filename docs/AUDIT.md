# Audit özeti (16.12.2026)

Siemens S7-1214C ile çalışan kamara fırınının operatör ekranı. WPF, .NET 8, Sharp7. Ekran 1024x768, dokunmatik. Makine sahada ÇALIŞIYOR.

## Çalışma şekli
- `Loading` PLC'ye bağlanır, sonra `MainWindow` açılır. Sayfalar `Pages` Frame'i içinde.
- `MainWindow`: 700 ms `UItimer` açık sayfanın `TimerAction()` metodunu çağırır, 300 ms `ThreadTimer` `Plc.PlcCycle()` çalıştırır.
- `Plc.cs`: DB2'den 134 bayt okur (`r_*`), DB3'ün 68 baytını okur/yazar (`w_*`, `writeBuffer`, `writereadBuffer`). Adresler PLC ile uyumlu, DEĞİŞMEZ.
- PLC'ye yazma deseni: `Array.Copy(Plc.writereadBuffer, Plc.writeBuffer, ...)` → `Plc.plcoku=false` → ilgili bit/alan → `Plc.plcyaz=true`.
- Adım yükleme: PLC `r_veriGeldi=false` yapınca HMI `seciliRecete.Adimlar[r_step]` değerlerini yazar (`MainPage.TimerAction`).
- Ayarlar `settings.xml` (`MainPage.GetSetting/SetSetting`, int), reçeteler `Recipes\*.json`, dil `lang.txt`.

## Bilinen HMI hataları (yalnız T16 düzeltir)
1. Adım yükleme yalnız `MainPage` açıkken çalışıyor; başka sayfadayken adım biterse fırın bekliyor.
2. Aktif reçete kaydedilmiyor; program yeniden açılınca alfabetik ilk reçeteye dönüyor.
3. `MainPage.xaml.cs` adım yüklerken DB3.DBD38'e (TcFarkHata) ayar yerine sabit 10 yazıyor.
4. Süresi 0 olan adım kabul ediliyor, PLC rampayı süreye bölüyor. `TempFark` 0/1 olursa `PlcCycle` yazmayı ve okumayı durduruyor.

## Kapsam dışı
PLC projesi (`PLC/`), sahada deneme, dağıtım. Gerçek PLC'ye bağlanılmaz.
