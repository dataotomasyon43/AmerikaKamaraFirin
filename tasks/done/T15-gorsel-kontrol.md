---
model: sonnet
max_turns: 30
---
# T15 Demo veriyle görsel kontrol

Oku: `tools/Screenshots/Program.cs`, `tools/screenshots.ps1`, `docs/tasarim/*.png`.

## Yap
- Mevcut araca modern ekranları ekle (1024x768): ana sayfa durmuş / çalışıyor / alarm, reçeteler, düzenleme, alarmlar, ayarlar, açık temada ana sayfa. Çıktı `docs/screenshots/modern/`. Klasik görüntüler de üretilmeye devam eder.
- Araç PLC'ye BAĞLANMAZ, uygulamanın gerçek ayar/reçete dosyalarına yazmaz.
- Her PNG'yi Read ile aç, `docs/tasarim` karşılığıyla karşılaştır. Taşan, kesilen, üst üste binen, okunmayan ne varsa modern XAML'da düzelt, yeniden üret.
- Klasik ana sayfa görüntüsü `docs/screenshots/01-ana-ekran.png` ile aynı kalmalı.

## Verify
`dotnet build AmerikaKamaraFirin.sln -v q --nologo`
`dotnet run --project tools/Screenshots -c Release -- docs/screenshots`


## Result (2026-12-16 11:35, sonnet)
Local build: dotnet ok

STATUS: SUCCESS
Files changed: `tools/Screenshots/Program.cs`, `AmerikaKamaraFirin/View/Modern/ModernMainPage.xaml` (kilitli klepe kutuları ve KAYDET artık saydam değil, gri ve okunur), `docs/screenshots/modern/` (yeni, 10 PNG)
Build/Test: `dotnet build AmerikaKamaraFirin.sln -v q --nologo` → 0 hata, 180 uyarı. `dotnet run --project tools/Screenshots -c Release -- docs/screenshots` → 3 klasik ve 10 modern görüntü üretildi; klasik PNG'lerde git farkı yok (`01-ana-ekran.png` aynı).
Remaining: PLC ile ilgili davranışlar donanimda dogrulanmadi. Taşma, kesilme veya üst üste binme görmedim. Tasarımdan farklı kalanlar (değiştirmedim):
- Ana sayfada "Reçete seçip KAYDET butonuna basın" ipucu yok.
- Alarm çubuğunda "Fırın durdu" yok, yalnız saat var.
- Grafik saat ekseni `2 sa` yerine `2:00` biçiminde.
- Düzenlemede baca başlıkları iki satır.
- "Recete G2" yazım hatası kaynak dosyasından geliyor ve klasik ekranda da var; düzeltmek klasik görüntüyü değiştirirdi.
