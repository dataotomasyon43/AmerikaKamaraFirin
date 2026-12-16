---
model: sonnet
max_turns: 25
---
# T14 Modern alarmlar ve ayarlar

Oku: `docs/tasarim/TASARIM.md` (bölüm 3 ve 4), `docs/tasarim/06`, `07`, `08`, `09` PNG'leri, `View/Alarms.xaml.cs`, `View/Settings.xaml.cs`, `TemaServisi.cs`, `FirinKontrol.cs`.

Ekran görüntüsü aracı, geçici proje veya klasör KURMA; görsel kontrol T15'in işi.

## Yap
- `View/Modern/ModernAlarms.xaml(.cs)`: iki sekme, klasikle aynı kaynaklar (`Globals.HataIcerigi`, `status_log.txt`). Dosya yoksa mevcut "log yok" yazısı. Geçmişte en yeni üstte.
- `View/Modern/ModernSettings.xaml(.cs)`: Pompa Hızı, Tema seçimi. Servis alanları klasikle aynı şifreyle açılır, sayfadan çıkınca yine gizlenir.
- Servis butonu yalnız "." yazısı: çerçeve, zemin, simge, ToolTip, üzerine gelme efekti YOK. İkincil yazı rengi, 56x56 dokunma alanı, sağ alt köşe.
- Şifreyi koda ikinci kez yazma, log'a veya sonuca yazma; klasikteki tek yerden kullan (gerekirse sabite taşı).

## Verify
`dotnet build AmerikaKamaraFirin.sln -v q --nologo`
