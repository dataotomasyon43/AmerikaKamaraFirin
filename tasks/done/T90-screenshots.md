model: sonnet
max_turns: 40
# T90 Site için demo veriyle ekran görüntüsü aracı — Amerika Kamara Fırın

## Bu uygulamaya özel notlar
Uygulama: `AmerikaKamaraFirin/` (WPF, net8.0-windows, `StartupUri="View/Loading.xaml"` + `OnStartup`, sln: `AmerikaKamaraFirin.sln`).
- ÇOK ÖNEMLİ: bu bir makine operatör yazılımı. Siemens S7 (Sharp7) PLC bağlantısı KURULMAYACAK, PLC'ye hiçbir değer yazılmayacak,
  veritabanı/log dosyasına yazılmayacak. `Loading` penceresi PLC'ye bağlanıyorsa onu hiç oluşturma; doğrudan operatör ekranlarını
  (View klasöründeki ana/fırın/trend/reçete sayfaları) demo veriyle kur.
- PLC'den okunan değerler ViewModel/model alanlarına bağlıysa bu alanları demo değerlerle doldur (bölge sıcaklıkları 180–240 °C,
  set değerleri, fan/brülör durumları, alarm listesinde 1–2 uydurma kayıt, trend grafiğinde son 2 saatin uydurma eğrisi).
  Değerleri dolduran kod PLC okuma döngüsünü başlatıyorsa onun yerine alanları doğrudan reflection ile set et.
- Çekilecek ekranlar: ana fırın operatör ekranı, trend/grafik ekranı, reçete veya alarm ekranı (hangileri varsa en anlamlı 3 tanesi).

## Amaç
Sitedeki (mygultekin-site) ürün/proje kartı için bu uygulamanın **demo veriyle** ekran görüntülerini üreten,
yalnızca geliştiricinin çalıştırdığı bir araç yaz ve görüntüleri üret. Uygulamanın kendisi BOZULMAYACAK.

## Örnek alınacak hazır uygulama (birebir aynı deseni kullan)
Aynı iş daha önce MyG.SiparisForm, MYG.HmiVncPanel ve MyG.ComManager repolarında yapıldı. Referans dosyalar bu repoya kopyalandı,
önce bunları oku ve uyarla (repo dışını okumaya çalışma):
- `tasks/ref/SiparisForm-screenshots.ps1.txt`      → `tools/screenshots.ps1` örneği
- `tasks/ref/SiparisForm-Screenshots.csproj.txt`   → `tools/Screenshots/Screenshots.csproj` örneği
- `tasks/ref/SiparisForm-Program.cs.txt`           → Demo verisi + sayfa sayfa çekim örneği
- `tasks/ref/Shot.cs.txt`                          → ortak yardımcı (WPF uygulamalarında `tools/Screenshots/Shot.cs` olarak ZATEN yerleştirildi; değiştirmeden kullan)

Desenin özü: uygulamanın `App` nesnesi oluşturulur, `InitializeComponent()` ile kaynaklar yüklenir,
`Shot.SkipAppStartup()` ile gerçek açılış (OnStartup / StartupUri) iptal edilir, ana pencere demo servis/veriyle
kurulur ama HİÇ GÖSTERİLMEZ, `Shot.Adopt()` ile içeriği ekran dışı bir pencereye taşınır, `Shot.Save()` ile 2x PNG alınır.
Private metot/alanlara gerekiyorsa reflection ile erişilir (uygulama koduna public API eklemek yerine).

## Kurallar (kesin)
1. Uygulamanın kaynak koduna DOKUNMA. Tek istisna: demo veri başka türlü verilemiyorsa, davranışı değiştirmeyen
   en küçük ek (ör. `internal` bir kurucu / `InternalsVisibleTo("<AracAdı>")`). Böyle bir ek yaptıysan sonuçta yaz.
2. Araç çözüme (.sln/.slnx) EKLENMEZ; CI/kurulum paketi/release'e girmez. csproj başına SiparisForm'daki açıklama yorumunu koy.
3. Araç gerçek dünyaya hiçbir şey yapmaz: ağ, port, PLC, seri port, sürücü kurulumu, registry, güncelleme denetimi,
   kullanıcı ayar dosyasına yazma, dış API çağrısı YOK. Ayar/veri gerekiyorsa `%TEMP%\myg-screenshots\<Uygulama>-demo-veri`
   altında uydurma veri kur, iş bitince sil.
4. Demo veri gerçekçi ama UYDURMA olsun (Türkçe, endüstriyel otomasyon bağlamı: Delta/Siemens PLC, fırın, pano vb.).
   Gerçek kişi adı, gerçek IP, gerçek müşteri/firma, şifre, token görünmesin. IP gerekiyorsa 192.168.1.x kullan.
5. Watchdog (90 sn) kullan; araç asla ekranda pencere/MessageBox bırakmasın.
6. Hedef çerçeve uygulamanın csproj'undaki `TargetFramework` ile AYNI olsun.

## Çıktılar
- `tools/Screenshots/Screenshots.csproj`, `tools/Screenshots/Program.cs`, `tools/Screenshots/Shot.cs`
- `tools/screenshots.ps1` (SiparisForm'dakinin uyarlanmışı; sahibi çift tıklayıp tekrar üretebilsin)
- `docs/screenshots/NN-kisa-ad.png` — 2 ile 4 arası görüntü, uygulamanın en anlamlı ekranları (aşağıdaki listeye bak).
  Pencere boyutu 1440x900 (uygulamaya uymuyorsa makul başka bir boyut), Scale=2.
- `docs/screenshots/captions.txt` — her satır: `dosya-adı.png | Kısa Türkçe açıklama` (site galerisinde başlık olacak).
- README'de "Ekran görüntüleri" bölümü yoksa ekle (docs/screenshots'taki PNG'leri gösteren markdown).

## Verify
- `dotnet build <uygulamanın sln/slnx'i>` hâlâ geçmeli (araç çözümde olmadığı için etkilenmemeli).
- `dotnet run --project tools/Screenshots -c Release -- docs/screenshots` çalışmalı ve çıkış kodu 0 olmalı.
- Üretilen HER PNG'yi Read ile aç ve bak: boş/siyah değil, demo veri görünüyor, yazılar okunuyor, gerçek veri/ayar yok.
  Bozuk görüntü varsa düzelt ve yeniden üret.
- `git status` ile uygulama kaynak dosyalarında (tools/, docs/, README dışında) değişiklik olmadığını doğrula.


## Result (2026-12-13 21:13, opus)
Local build: dotnet ok

Önceki denemenin çıktıları doğruydu; tek eksik olarak artık kalan `tools/shotlog.txt` dosyasını sildim. Ardından iki Verify komutunu yeniden çalıştırdım, ikisi de geçti.
- **Ekranlar:** üç görüntü var, hepsi 2048x1536 (1024x768 pencere, ölçek 2x). 1440x900 yerine bu boyut kullanıldı, çünkü uygulama 1024x768'e göre tasarlanmış.
  - `01-ana-ekran.png`: fırın operatör ekranı. Bölge sıcaklıkları 204–213 °C, son 2 saatin trend eğrisi, kapılar, klepeler ve akım değerleri.
  - `02-receteler.png`: üç uydurma reçete.
  - `03-alarmlar.png`: iki uydurma alarm kaydı.
- **Görüntü kontrolü:** üçünü de açıp baktım. Boş veya siyah değiller, yazılar okunuyor, gerçek veri ya da ayar görünmüyor.
- **PLC ve uygulama kodu:** PLC'ye bağlanılmıyor, hiçbir değer yazılmıyor. `Loading` penceresi hiç oluşturulmuyor; PLC'den okunan değerler reflection ile doğrudan set ediliyor. Uygulama kaynak koduna hiç dokunulmadı.
- **Kurala uymayan nokta:** uydurma reçeteler ve `settings.xml`, kuralın istediği `%TEMP%\myg-screenshots\<Uygulama>-demo-veri` klasörüne değil, aracın kendi derleme klasörüne (`tools/Screenshots/bin/...`) yazılıyor. Bunun sebebi uygulamanın bu dosyaları kendi çalışma klasöründen okuması. İş bitince siliniyorlar; çalıştırmadan sonra bin klasöründe kalmadıklarını kontrol ettim.
- **`.gitignore`:** içindeki `logs/` satırı bu görevin işi değil, büyük olasılıkla görevleri çalıştıran sistem ekledi. Dokunmadım.
STATUS: SUCCESS
Files changed: tools/Screenshots/Screenshots.csproj, tools/Screenshots/Program.cs, tools/Screenshots/Shot.cs, tools/screenshots.ps1, docs/screenshots/01-ana-ekran.png, docs/screenshots/02-receteler.png, docs/screenshots/03-alarmlar.png, docs/screenshots/captions.txt, README.md (Ekran görüntüleri bölümü); tools/shotlog.txt silindi
Build/Test: `dotnet build AmerikaKamaraFirin/AmerikaKamaraFirin.sln` → başarılı, 0 uyarı / 0 hata; `dotnet run --project tools/Screenshots -c Release -- docs/screenshots` → 3 PNG üretildi, hata yok, araç normal kapandı; `git status` → uygulama kaynak dosyalarında değişiklik yok
Remaining: none
