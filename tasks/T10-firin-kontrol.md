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
