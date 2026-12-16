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


## Result (2026-12-16 11:29, sonnet)
Local build: dotnet ok

STATUS: SUCCESS
Files changed: `AmerikaKamaraFirin/View/Modern/ModernRecipe.xaml`, `ModernRecipe.xaml.cs`, `ModernReceteDuzenle.xaml`, `ModernReceteDuzenle.xaml.cs` (yeni); `View/Modern/ModernMainWindow.xaml.cs` (REÇETELER menüsü yeni sayfaya bağlandı); `View/Modern/Temalar/Stiller.xaml` (`OutlineButtonStyle` eklendi)
Build/Test: `dotnet build ../AmerikaKamaraFirin.sln -v q --nologo` → başarılı, 0 hata, 180 uyarı (yeni dosyaların adı uyarılarda bulunmadı). `.csproj` SDK tipinde olduğu için `<Compile Include>` eklenmedi.
Remaining:
- Arayüz çalıştırılmadı; görsel kontrol T15'te. Kabul ölçütü (3. adım silinince 1-4 numaralama) yalnız kod üzerinden kontrol edildi.
- Tasarımdan fark: baca sütun başlıkları "Baca G1 (%)" yerine iki satır ("Baca Açıklığı (%)" / "Grup 1"), çünkü kısa metin için resx anahtarı yok.
- Klasikteki davranış korundu: EKLE sonrası sıcaklık ve süre kutuları boşalır; 0 süreli adım kabul edilir (T16 konusu).
