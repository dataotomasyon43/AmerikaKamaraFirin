---
model: sonnet
max_turns: 30
---
# T11 Tema seçimi ve modern pencere iskeleti

Önce `docs/tasarim/TASARIM.md` ("İskelet", "Renkler") ve `docs/tasarim/01-ana-sayfa-durmus.png`, `03-ana-sayfa-alarm.png` oku. Kod: `View/MainWindow.xaml(.cs)`, `View/Loading.xaml.cs`, `View/Settings.xaml(.cs)`, `View/MainPage.xaml.cs` (yalnız GetSetting/SetSetting), `App.xaml`, `FirinKontrol.cs`.

## Yap
1. `settings.xml` yeni ayar `Tema`: 0 = Klasik (VARSAYILAN), 1 = Modern. Ayar dosyasında yoksa Klasik. `ModernAcik`: 0 koyu, 1 açık.
2. `Loading` bitince ayara göre `MainWindow` veya `View/Modern/ModernMainWindow` açar.
3. Klasik `Settings` sayfasına, mevcut öğelerin yerini değiştirmeden, boş alana küçük bir "Tema: Klasik / Modern" seçimi ekle. "." butonu aynen kalır.
4. Tema değişince dil değişimindeki yöntemle program yeniden başlar. Fırın çalışıyorsa veya duraklatılmışsa (`Plc.r_firinDurum || Plc.r_total_elapsed_time > 0`) seçim kilitlidir ve nedeni yazar. Bu ortak kontrolü `TemaServisi.cs` içine koy, modern Ayarlar da kullanacak.
5. `View/Modern/Temalar/Koyu.xaml`, `Acik.xaml`, `Stiller.xaml`: `tasks/ref/*.txt` dosyalarından uyarla. Yalnız modern pencerenin `Resources` bölümünde yüklenir, `App.xaml`'a eklenmez ki klasik görünüm etkilenmesin.
6. `ModernMainWindow`: üst çubuk, Frame, alt menü, alarm çubuğu, geri sayım, iki zamanlayıcı (klasik pencereyle aynı süre ve görevler). Debug'da normal, Release'de tam ekran. Sayfalar şimdilik boş `Page`.
7. Yeni yazılar `Resources.resx`, `Resources.tr.resx`, `Resources.Designer.cs` içine (İngilizce ve Türkçe).

## Kabul
- Ayar yokken program bugünküyle birebir aynı açılır ve görünür.
- Alarm çubuğu alarm yokken yok, varken her sayfada var. RESETLE klasik `ResetAlarm_Click` ile aynı işi yapar.

## Verify
`dotnet build AmerikaKamaraFirin.sln -v q --nologo`


## Result (2026-12-16 00:34, sonnet)
Local build: dotnet ok

STATUS: SUCCESS
Files changed: AmerikaKamaraFirin/TemaServisi.cs (yeni), View/Modern/ModernMainWindow.xaml(.cs) (yeni), View/Modern/Temalar/{Koyu,Acik,Stiller}.xaml (yeni), View/Loading.xaml.cs, View/Settings.xaml(.cs), Resources.resx, Resources.tr.resx, Resources.Designer.cs (csproj SDK tarzı olduğu için `<Compile Include>` gerekmedi)
Build/Test: `dotnet build AmerikaKamaraFirin.sln -v q --nologo` → 0 hata, 178 uyarı. Program çalıştırılmadı; görünüm, tema geçişi ve alarm çubuğu denenmedi; PLC davranışı donanimda dogrulanmadi.
Remaining:
- **T12–T14 bitmeden sahada Modern seçilmemeli.** Sayfalar boş olduğu için reçete adımı PLC'ye yüklenmez ve "reçete tamamlandı" işlenmez.
- Modern temadan arayüzle Klasik'e dönülemez (modern Ayarlar henüz yok). Dönmek için `settings.xml` içinde `Tema` değerini 0 yapın.
- Alarm çubuğunda şartnamedeki gibi yalnız saat yazıyor; görseldeki "Fırın durdu" ifadesi eklenmedi.
- Ayar dosyasında `Tema` yoksa ilk açılışta `0` olarak eklenir; görünüm Klasik kalır.
