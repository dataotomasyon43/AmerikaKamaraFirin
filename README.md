# Amerika Kamara Fırın

<p align="center">
  <strong>Endüstriyel fırın için WPF operatör arayüzü</strong><br>
  Siemens S7 PLC bağlantısı ve fırın çalışma adımlarını yönetmek için geliştirilmiş Windows uygulaması.
</p>

<p align="center">
  <img alt=".NET" src="https://img.shields.io/badge/.NET-8.0%20Windows-512BD4?logo=dotnet&logoColor=white">
  <img alt="UI" src="https://img.shields.io/badge/UI-WPF-0078D4?logo=windows&logoColor=white">
  <img alt="PLC" src="https://img.shields.io/badge/PLC-Siemens%20S7-009999">
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%20x64-blue">
</p>

---

## Genel Bakış

Bu proje, endüstriyel fırın kontrolü için hazırlanmış bir C# WPF masaüstü uygulamasıdır. Proje dosyasında .NET 8 Windows hedefi, Sharp7 PLC haberleşme kütüphanesi ve fırın arayüzüne ait görsel kaynaklar tanımlıdır.

## Teknolojiler

- C# ve .NET 8 (Windows)
- WPF
- Sharp7 ile Siemens S7 haberleşmesi
- XamlAnimatedGif
- XAML tabanlı operatör arayüzü

## Uygulama Alanları

- 🔥 Fırın makinesi için operatör ekranı
- 🔌 PLC bağlantı katmanı
- ⚙️ Çalışma adımları ve yapılandırma sınıfları
- 🖼️ Fırın, klepe ve durum görselleri

> Kesin PLC adresleri, sıcaklık kontrol stratejisi ve güvenlik interlock'ları için kaynak kod ile PLC projesi birlikte incelenmelidir. README, tek başına makinenin güvenlik fonksiyonlarının doğrulandığı anlamına gelmez.

## Ekran görüntüleri

Görüntüler PLC'ye bağlanmadan, uydurma demo değerlerle üretilmiştir (`tools\screenshots.ps1`).

![Ana ekran](docs/screenshots/01-ana-ekran.png)
![Reçeteler](docs/screenshots/02-receteler.png)
![Alarmlar](docs/screenshots/03-alarmlar.png)

## Derleme

1. Windows üzerinde .NET 8 SDK kurun.
2. Visual Studio'da AmerikaKamaraFirin.sln dosyasını açın.
3. NuGet paketlerini geri yükleyin.
4. x64 hedefinde Release derlemesi alın.
5. PLC IP adresini, S7 bağlantı parametrelerini ve veri bloklarını hedef makineyle eşleştirin.

Komut satırı:

- dotnet restore .\\AmerikaKamaraFirin.sln
- dotnet build .\\AmerikaKamaraFirin.sln -c Release

## Devreye Alma Notları

- Canlı PLC'ye bağlanmadan önce simülasyon veya test ortamında ekran ve veri akışını doğrulayın.
- PLC adresleri ve DB alanlarını makinenin gerçek programıyla karşılaştırın.
- Isıtıcı çıkışları ve klepe hareketleri için güvenli duruş ve limit koşullarını doğrulayın.
- PLC bağlantısı kesildiğinde uygulamanın ve makinenin nasıl davranacağını test edin.

## Lisans ve Kullanım

Bu depo endüstriyel kontrol yazılımı içerir. Yeniden dağıtım koşullarını ve bağlı kütüphanelerin lisanslarını kontrol edin. Gerçek makinede kullanımdan önce yetkin mühendislik doğrulaması ve kontrollü devreye alma gerekir.
