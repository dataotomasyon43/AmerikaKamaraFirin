---
model: sonnet
max_turns: 30
---
# T13 Modern reçeteler ve reçete düzenleme

Oku: `docs/tasarim/TASARIM.md` (bölüm 2), `docs/tasarim/04-receteler.png`, `05-recete-duzenle.png`, `View/Recipe.xaml.cs`, `View/ReceteDuzenle.xaml.cs`, `Adim.cs`, `Recete.cs`, `View/Modern/Temalar/Stiller.xaml`.

Ekran görüntüsü aracı, geçici proje veya klasör KURMA; görsel kontrol T15'in işi.

## Yap
- `View/Modern/ModernRecipe.xaml(.cs)` ve `View/Modern/ModernReceteDuzenle.xaml(.cs)`.
- Dosya adı, JSON biçimi, silme onayı ve yeni reçete davranışı klasikle aynı; iki tema aynı reçete dosyalarını kullanır.
- Klasik `Recipe` sınıfındaki statik `StaticWrapPanelInstance`'a bağımlı olma; liste düzenleme kapanınca yenilensin.
- Her satırda SİL aradaki adımı da siler, numaralar yenilenir, son adım silinemez (mevcut mesaj).
- Yeni Adım satırı + EKLE. Değerler mevcut `Numpad` ve aynı sınırlarla, ad mevcut `Keyboard` ile.
- KAYDET'e basmadan kapatılırsa değişiklik listeye yansımaz (adımların kopyası üzerinde çalış).

## Kabul
5 adımlı reçetede 3. adım silinince kalanlar 1-4 numaralı ve değerleri doğru.

## Verify
`dotnet build AmerikaKamaraFirin.sln -v q --nologo`
