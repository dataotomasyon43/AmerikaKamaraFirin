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
