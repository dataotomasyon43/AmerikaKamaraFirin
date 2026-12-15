---
model: opus
max_turns: 30
---
# T10 PLC işlerini ortak sınıfa taşı (davranış aynı)

İki arayüz (klasik ve modern) aynı PLC kodunu kullanacak. Bu görev yalnız taşımadır, DAVRANIŞ DEĞİŞMEZ.

Oku: `AmerikaKamaraFirin/View/MainPage.xaml.cs`, `Plc.cs`, `View/Alarms.xaml.cs`, `View/Settings.xaml.cs`, `View/MainWindow.xaml.cs`.

## Yap
`AmerikaKamaraFirin/FirinKontrol.cs` (static):
- `bool AyarSenkronVeReceteBitti()`: `MainPage.TimerAction` başındaki `if (Plc.plcokundu) {...}` bloğu. Reçete tamamlandıysa true döner, mesajı sayfa gösterir.
- `void AdimYukle()`: `if (!Plc.r_veriGeldi && ...)` bloğu aynen (sabit 10 dahil, onu T16 düzeltecek).
- Modern arayüz için komutlar: `KapiKomut(int setBit, int clearBit)`, `DamperYaz(int no, int deger)`, `SirenSustur()`, `HataReset()`, `PompaHiziYaz`, `MinTempYaz`, `TempFarkYaz`. Gövdeleri klasik ekrandaki karşılıklarıyla bit bit aynı.
- Klasik `MainPage.TimerAction` yalnız ilk iki metodu eski yerlerinden, aynı sırayla çağırır. Diğer klasik kodlara dokunma.

## Kabul
- `git diff`: taşınan satırlar dışında fark yok, DB adresleri ve bit numaraları aynı.
- XAML değişmedi.

## Verify
`dotnet build AmerikaKamaraFirin.sln -v q --nologo`


## Result (2026-12-16 00:30, opus)
Local build: dotnet ok

- **`AdimYukle()`**: adım yükleme bloğunun aynısı, `SetDIntAt(38, 10)` sabiti de duruyor. Adresler: 2, 6, 10, 22, 26, 42.2, 42.3, 38, 64.
- **Komutlar**: her biri klasik ekrandaki karşılığıyla aynı bitleri yazıyor:
  - `KapiKomut(setBit, clearBit)`: byte 0. Klasik ekrandaki 8 butonun bit eşleşmesi kod içinde yorum olarak yazılı.
  - `DamperYaz(no, deger)`: no=1 için adres 30 ve `Damper1` ayarı, no=2 için adres 34 ve `Damper2` ayarı. 1 ve 2 dışındaki `no` değerinde hata fırlatıyor.
  - `SirenSustur()`: 50.1.
  - `HataReset()`: 42.4. `Globals.HataIcerigi` temizliği sayfada kalıyor.
  - `PompaHiziYaz`: Word 48 ve `Frekans` ayarı.
  - `MinTempYaz`: DInt 52 ve `MinTemp` ayarı.
  - `TempFarkYaz`: DInt 38 ve `TempFark` ayarı.
- **`MainPage.TimerAction`**: iki blok yerine eski yerlerinde, aynı sırayla `FirinKontrol` çağrıları var. Başka klasik koda ve XAML'e dokunulmadı.
- **Fark**: Reçete tamam mesajı artık PLC yazımından sonra oluşturuluyor (eskiden önce oluşturulup sonra gösteriliyordu). PLC'ye yazılan değerler aynı.
STATUS: SUCCESS
Files changed: AmerikaKamaraFirin/FirinKontrol.cs (yeni), AmerikaKamaraFirin/View/MainPage.xaml.cs
Build/Test: `dotnet build AmerikaKamaraFirin.sln -v q --nologo` → 0 hata (172 uyarı, önceden de olan uyarılar). Davranış donanımda dogrulanmadi.
Remaining: `AdimYukle` içindeki `38 ← 10` sabiti ve `Globals.seciliRecete` null olabilir uyarısı olduğu gibi duruyor (T16'ya bırakıldı).
