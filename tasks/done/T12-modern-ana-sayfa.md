---
model: sonnet
max_turns: 25
---
# T12 Modern ana sayfa

Oku: `docs/tasarim/TASARIM.md` (bölüm 1), `docs/tasarim/01`, `02`, `03` PNG'leri, `View/MainPage.xaml(.cs)`, `FirinKontrol.cs`, `View/Modern/ModernMainWindow.xaml`, `View/Modern/Temalar/Stiller.xaml`.

## DURUM: sayfa yazıldı (commit d3a5ac0), BAŞTAN YAZMA
Kod gözden geçirildi: kapı bitleri, klepe adresleri, kilitler, görseller ve süreler klasikle aynı. Yalnız şunlar kaldı:
1. `ModernMainPage.xaml.cs` `CreateTrendCanvas`: G1 ve G2 reçete eğrileri aynı olunca G1 (yeşil) görünmüyor. G1 eğrisinin `StrokeThickness` değeri 4 olsun, G2 2 kalsın (tasarım 02'deki gibi ikisi de görünür).
2. Verify komutunu çalıştır.
3. Klasik `MainPage.xaml` ile öğe öğe karşılaştır, eksik varsa tamamla, kısa listeyi sonuca yaz.
Ekran görüntüsü aracı, geçici proje veya klasör KURMA; görsel kontrol T15'in işi.

## Yap (ilk görev metni, başvuru için)
- `View/Modern/ModernMainPage.xaml(.cs)`. Üst bölüm sabit konumlu `Canvas`.
- Görseller hazır: `View/Modern/images/*.png` (csproj'a `Resource` olarak ekle). Klasik görselleri değiştirme.
- `TimerAction()` klasik sayfanın TÜM göstergelerini karşılar: durum, hedef/süre/baca, 4 sıcaklık, akımlar, klepe açıklığı ve dönüşü, kapı görselleri, kapı buton renkleri, süreler, kilitler, canlı grafik. PLC işleri için yalnız `FirinKontrol` kullan.
- Adım Geçen Zaman `Plc.r_elapsedTime` göstersin (klasikte yanlışlıkla toplam süre yazılıyor, klasiğe dokunma).
- Dizin dışına çıkma: `r_step` geçersizse hedef satırını boş bırak, çökme.
- Klepe kutusu mevcut `Numpad` (0-100), reçete listesi ve KAYDET klasik `btnReceteSec_Click` ile aynı iş.
- Grafik: klasik hesabın aynısı, artı eksen yazıları. Tüm sıcaklıklar 0 ise bölme hatası olmasın.

## Kabul
Klasik sayfadaki her öğenin karşılığı var. Sonuçta öğe öğe kısa liste yaz.

## Verify
`dotnet build AmerikaKamaraFirin.sln -v q --nologo`


## Result (2026-12-16 11:25, sonnet)
Local build: dotnet ok

| 4 renk açıklaması (lejant) | Sıcaklık değerlerinin yanındaki renk çubukları ve etiketleri |
| 4 sıcaklık | Var |
| Geçen Zaman ve Adım Geçen Zaman | Var, adım süresi `r_elapsedTime` |
| Grup 1 ve Grup 2 akımları | Var |
| Reçete Seç başlığı, liste, KAYDET | Var, aynı kilitler |
| "Reçete tamam" mesajı, canlı veri kaydı ve geri yükleme | Var |
Klasikten ve tasarımdan gördüğüm küçük farklar (bunları değiştirmedim):
- **Akımlar:** klasik yalnız fırın çalışırken güncelliyor, modern her tikte güncelliyor.
- **KAYDET:** modern eski canlı eğriyi hemen siliyor. Klasik kodda eğrinin noktaları temizlenmiyor.
- **Saat ekseni:** modern `2:00` biçiminde yazıyor, tasarım 02'de `2 sa` var.
Görsel kontrol yapılmadı (T15). PLC ile ilgili davranışlar donanimda dogrulanmadi.
STATUS: SUCCESS
Files changed: AmerikaKamaraFirin/View/Modern/ModernMainPage.xaml.cs
Build/Test: `dotnet build AmerikaKamaraFirin.sln -v q --nologo` (Bash aracında) → başarılı, 0 hata, 180 uyarı. `ModernMainPage.xaml.cs:306` satırında bir CS8601 null uyarısı var.
Remaining: Görsel kontrol T15'te; donanimda dogrulanmadi; yukarıdaki 3 küçük fark
