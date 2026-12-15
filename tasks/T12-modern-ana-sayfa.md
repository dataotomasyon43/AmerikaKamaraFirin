---
model: opus
max_turns: 35
---
# T12 Modern ana sayfa

Oku: `docs/tasarim/TASARIM.md` (bölüm 1), `docs/tasarim/01`, `02`, `03` PNG'leri, `View/MainPage.xaml(.cs)`, `FirinKontrol.cs`, `View/Modern/ModernMainWindow.xaml`, `View/Modern/Temalar/Stiller.xaml`.

## Yap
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
