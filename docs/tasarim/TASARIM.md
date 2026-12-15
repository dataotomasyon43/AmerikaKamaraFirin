# Modern tema tasarım şartnamesi

Ekran TAM 1024x768. Görseller bu klasörde (`01..10-*.png`, 1:1 piksel). Ölçü gerekirse `html/` altındaki aynı adlı kaynağa bak, HTML'i kopyalama, WPF karşılığını yaz.

**Ana kural:** Kullanım klasik arayüzle BİREBİR aynı. Klasik ekrandaki her öğe müşteri isteğidir: öğe çıkarma, yeni işlev ekleme, sıra değiştirme. Değişen yalnız görünüm.

## İskelet (tüm sayfalar)
| Alan | Yükseklik | İçerik |
|---|---|---|
| Üst çubuk | 70 | Logo (solda, dokununca klasikteki gibi programı kapatır), "KAMARA FIRINI", koyu/açık butonu 56x56, dil seçimi 104x56 |
| Sayfa | 626 | Frame |
| Menü | 72 | ANA SAYFA, ALARMLAR, REÇETELER, AYARLAR. 4 eşit sütun, simge + yazı. Seçili: turuncu yazı, üstte 4 px turuncu çizgi, %11 turuncu dolgu |

**Alarm anında** üst çubuğun yerine aynı yükseklikte alarm çubuğu gelir (zemin #43211F, altta 3 px kırmızı): uyarı simgesi, alarm adı (son alarm), altında saat, sağda SİRENİ SUSTUR (196x54) ve RESETLE (160x54). HER sayfada görünür, alarm yokken hiç görünmez. Sayfa içeriği kaymaz.
- Çubuk görünür: `Globals.HataIcerigi != ""` veya `Plc.r_siren`. SİRENİ SUSTUR yalnız `Plc.r_siren` iken görünür.
- Geri sayım (`lbl_geriSayim`) klasikteki koşullarla sayfanın ortasında büyük yazıyla durur.

## Renkler (koyu / açık)
Temel: `tasks/ref/DarkTheme.xaml.txt`, `tasks/ref/LightTheme.xaml.txt`. Ek olarak: G1 reçete = OkColor, Grup 1 = #FFE04D / #8A6D00, G2 reçete = ModeOtomatikColor, Grup 2 = #F79A40 / #A85500. Vurgu YAZISI koyuda #F79A40, açıkta #A85500 (dolgu ve çizgi #F28C28).
Yazı tipi Segoe UI, sayılar Consolas Bold. Kart köşesi 8, kenarlık 1 px PanelBorder. En küçük yazı 14, dokunulan her şey en az 48 px.
Buton stilleri: `tasks/ref/App-Styles.xaml.txt` (`CommandButtonStyle`: kart zemin, renkli simge/yazı, aktifken 2 px renkli kenar + alt çizgi).

## 1. Ana sayfa (01 durmuş, 02 çalışıyor, 03 alarm)
Üst bölüm 322 px, konumlar sayfa sol üstüne göre:
- Fırın (312,36) 400x275. Sol kapı (162,12) 150x300, sağ kapı (712,12) 150x300; 4 duruma göre görsel klasikteki koşullarla seçilir.
- Klepeler: sol (355,66) 100x45, dönme merkezi (10,10), açı `-(damper1/2)`; sağ (571,66) 100x45, merkez (90,10), açı `damper3/2`. Göbekler (322,71) ve (622,71) 80x40, üzerinde gerçek açıklık yazısı.
- Klepe ayar kutuları (322,6) ve (606,6) 96x50. Çalışırken kilitli.
- Kapı panelleri 150x148: (8,10), (8,166), (866,10), (866,166). Sol üst: YUKARI, AŞAĞI. Sol alt: AÇ (sol ok), KAPAT (sağ ok). Sağ üst: AŞAĞI, YUKARI. Sağ alt: AÇ (sağ ok), KAPAT (sol ok).
- Kapı butonu renkleri klasikteki kurallarla: zaten o konumda = gri, komut verilmiş = turuncu (aktif), diğer = yeşil. Butonlar klasikte kilitlenmiyor, burada da kilitleme.
Alt bölüm 292 px:
- Sol kart 704 px: "Fırın Durumu: ..." (çalışıyor yeşil, duraklatıldı sarı, durduruldu kırmızı), hedef/süre/baca satırı, solda 4 sıcaklık (Reçete G1, Grup 1, Reçete G2, Grup 2), sağda grafik (2 reçete eğrisi, 2 canlı eğri, adım çizgileri, °C ve saat eksen yazıları).
- Sağ kart: Geçen Zaman, Adım Geçen Zaman (yalnız çalışırken), Grup 1/2 akım, Reçete Seç listesi (`Ad (saat:dk)`), KAYDET. Liste ve KAYDET klasikteki gibi yalnız fırın durmuşken açık.

## 2. Reçeteler (04) ve düzenleme (05)
- 3 sütun kart, 184 px. İlk kart "Yeni Reçete". Kartta SİL (76x48), ad, iki renkli eğri, "Toplam Süre". Karta dokununca düzenleme açılır. Dikey kaydırma.
- Düzenleme modal: Reçete Adı, adım tablosu (Adım, Grup 1, Grup 2, Süre, Baca G1, Baca G2), HER satırda SİL (aradaki adım da silinir, numaralar yenilenir, en az 1 adım kalır), altta sabit "Yeni Adım" satırı + EKLE, KAYDET, sağ üstte kapat. 5 adımdan fazlası kaydırılır.

## 3. Alarmlar (06, 07)
İki sekme: Alarmlar, Geçmiş Alarmlar. Alarmlar sekmesinde sağ altta ALARMLARI TEMİZLE (alarm varken).

## 4. Ayarlar (08, 09)
- Pompa Hızı (0-60 Hz), Tema: KLASİK / MODERN.
- Servis alanları (Minimum Kapı Açma Sıcaklığı, Termokupl Hata Toleransı) şifre girilene kadar HİÇ görünmez.
- Servis butonu klasikteki gibi sağ altta yalnız bir NOKTA ("."), çerçevesiz, simgesiz, ipucu (ToolTip) yok. Dikkat çekmemesi özellikle isteniyor. Dokunma alanı 56x56.
