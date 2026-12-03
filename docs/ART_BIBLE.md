# FENER BEKÇİLERİ — Sanat Kitabı (Art Bible)

Yayıncı notu (kullanıcı = publisher): **"AI slop" görünmeyecek. Yapay zekâ yaptığı belli olmayacak — özellikle arayüz ve modeller.** Bu dosya tüm agent'lar için bağlayıcıdır.

## Neyi YAPMIYORUZ (AI/placeholder kokan şeyler)
- Unity varsayılanları: varsayılan gri malzeme, varsayılan skybox, kapsül/küp karakter, varsayılan Arial/LegacyRuntime font, varsayılan UI sprite'ı (yuvarlak köşeli beyaz kutu), varsayılan buton geçiş renkleri.
- Üst üste konmuş ham primitive'ler (küp+silindir = "ev"). Her model birçok bilinçli parçadan oluşur ve bir **silüeti** vardır.
- Kusursuz simetri ve kusursuz düzlük: her şey dümdüz, aynı boyda, aynı aralıkta, aynı renkte.
- Generic "AI arayüzü": mor-mavi gradyanlar, glassmorphism/blur paneller, neon kenarlıklar, emoji ikonlar, her yerde ortalanmış büyük başlık + alt yazı, "Welcome to…" metinleri, rastgele parlama efektleri, çok fazla yuvarlak köşe ve gölge.
- Generic metinler: "Epic Adventure Awaits!", "Start Your Journey" gibi. Metinler oyunun dünyasından konuşur (fener idaresi, bekçi defteri, vardiya).
- Rastgele renk paleti; her model kendi kafasına göre renkli.

## Neyi YAPIYORUZ
### Genel ton
Sıcak-soğuk kontrastlı, el yapımı hissi veren stilize low-poly. Referans duygusu: eski bir 1950'ler Kuzey Ege/Karadeniz fener idaresi — boyası dökülmüş ahşap, pirinç, kırmızı-beyaz kule, tuzlu rüzgâr, gaz lambası. Komik ama atmosferik.

### Palet (yaklaşık 14 renk, hepsi bundan türetilir)
- Gece: `#141A2E` (derin lacivert), `#26304F`, `#3D4A6B` (soğuk gölge)
- Fener ışığı / pencere: `#FFC867` (sıcak), `#FF9E3D` (turuncu)
- Kule: `#C8423A` (solgun kırmızı), `#EDE6D6` (kirli beyaz)
- Ahşap: `#7A5235`, `#9C6B43`, `#5A3B26`
- Kaya: `#5F6672`, `#808894` · Çimen/yosun: `#4F6B3A`, `#6E8A4B` · Kum: `#C9B48A`
- Pirinç/metal: `#B88A3E` · Hortlak: `#7FE3E0` (camgöbeği, sadece göz/parlama)
Gölgeler griye değil **maviye/mora** kayar; ışıklar sarıya kayar.

### Modelleme kuralları
- **Abartılı oranlar**: karakterler tıknaz, büyük el ve botlar, büyük kafa; binalar hafif yamuk/şişkin; kule hafif konik ve çok hafif eğik.
- **Kusur ve eskime**: tahtalar farklı genişlik/uzunlukta, bazıları ±2–4° eğik, bazıları eksik/kırık; çatı ortadan hafif çökük; kenarlarda pah (bevel) — ham 90° keskin küp yok; taşlar düzensiz; çit direkleri farklı boyda.
- **Renk varyasyonu**: her tahta/taş/kiremit vertex color ile palet renginden ±%6–10 parlaklık/ton farkı. Kenarlara ve alt kısımlara hafif koyulaşma (fake AO / kir), üst kenarlara hafif açıklık.
- **Detay yoğunluğu tutarlı**: önemli objeler (fener, kulübe, karakter, hortlak) en detaylı; dolgu objeleri sade ama yine silüetli.
- **Karakter**: tulumlu bekçi — yuvarlak gövde, tulumun askısı ve cep detayı, düğmeler, kocaman beyaz gözler + koyu göz bebekleri (göz bebekleri hafif içe bakar = sevimli/aptal), ağız ayrı parça, eldiven ve botlar ayrı parça, kafa hafif öne eğik. Şapkalar karakterli (korsan şapkasında kafatası amblemi, kaptan şapkasında çapa amblemi vb.).
- **Hortlak**: uzun, ince, kambur; yırtık pelerin kenarı (düzensiz üçgenler); yüz yok, sadece iki parlak göz; kollar çok uzun.
- Ölçek: oyuncu 1.7 m; kapı 2.1 m; merdiven basamağı 0.2 m yükseklik.

### Işık ve atmosfer
- Gece okunaklı olmalı (oyuncu karanlıkta kaybolmamalı): ay ışığı soğuk mavi, ambient lacivert; ama yol/patika ve önemli objeler hafif daha açık. Pencereler, fenerler, fener ışını sıcak ışık adaları yaratır.
- Sis: renkli (lacivert-mor), mesafe ile yoğun; ışık hüzmeleri sis içinde görünür.
- Post: Bloom ölçülü (göz kamaştırmaz), ACES, hafif vignette, çok hafif film grain. Aşırı efekt yok.

### Arayüz (UI) kuralları — DİEGETİK / TEMATİK
- Tema: **fener idaresinin evrakı ve bekçi defteri**. Paneller: eski kâğıt/karton dokusu (kodla üretilmiş: kâğıt tonu `#E9DFC7`, hafif lekeler, kenarlarda koyulaşma, yırtık/tırtıklı kenar), mürekkep rengi yazı `#2A2620`, kırmızı **mühür/damga** vurguları (`#B3362C`), pirinç plaka butonlar, telgraf/teleks hissi veren daktilo etiketleri.
- Ana menü: arka planda gerçek sahne (fener ışını dönerken sisli ada, kamera yavaşça süzülür), sol tarafta bekçi defteri sayfası gibi menü; seçenekler el yazısı/daktilo karışımı ("Vardiyayı Aç", "Bir Fenere Katıl", "Ayarlar", "Evine Dön"). Logo: "FENER BEKÇİLERİ" — kodla çizilmiş amblem (fener silüeti + iki çapraz anahtar, damga gibi).
- HUD minimal ve köşelerde: yakıt = pirinç göstergeli ibre/kadran veya cam tüp içinde sıvı; saat = cep saati kadranı (22:00→06:00); kota = defter köşesine tutturulmuş küçük fiş ("Bu gece: 120 / 210 ₺"). Para birimi kuruşlu "₺" değil, oyuna ait "akçe"/"$" — **"Akçe"** kullan (ör. "45 akçe").
- Etkileşim ipucu: ekranın ortasının altında küçük, mürekkep-kâğıt etiket: "[E] Taşı". Tuş ikonları: kodla çizilmiş tuş kapağı (keycap) sprite'ı.
- Fontlar: projeye 3. parti font KOPYALANMAZ. Çalışma zamanında Windows'ta yüklü fontlar kullanılır: `Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Cambria","Times New Roman"}, size)` başlıklar/defter için, `new[]{"Bahnschrift","Segoe UI","Arial"}` sayılar/etiketler için; bulunamazsa yerleşik font. (Font dağıtılmaz, kullanıcının sisteminden okunur.)
- Animasyon: paneller kâğıt gibi hafif dönerek/kayarak gelir, damga "TAK" diye vurulur (ses + ölçek), ibreler yaylı hareket eder. Ani beliren/kaybolan generic fade yok.
- Sonuç ekranı: "VARDİYA RAPORU" — daktilo ile yazılıyormuş gibi satır satır, sonunda büyük kırmızı damga: "BAŞARILI" / "İHTAR".
### Yazı / metin kuralları (publisher: "görev yazıları da AI slop olmasın")
- Ses: yorgun, alaycı, hafif bürokratik bir 1950'ler fener idaresi müdürü + beceriksiz bekçilere sabrı tükenmiş bir telgrafçı. Kısa, somut, esprili; asla motivasyon posteri dili değil.
- YASAK: "Maceraya hazır mısın?", "Haydi!", "Harika iş!", "Unutma ki...", "Şimdi ise...", ünlem yağmuru, emoji, aynı kalıbın tekrarı ("X'i Y yap" x10), tire ile uzatılmış açıklama cümleleri, İngilizceden çeviri kokan yapılar ("bir X'e sahip ol").
- YAP: Emir kipi + yer + neden, en fazla ~6 kelime: "Dişli sıkıştı. Lamba odası." / "Varil boşaldı, yenisini bul." / "Gemi geliyor — ışık yanık olsun." Bazen kuru espri: "Vazo kırıldı. Müdürlük not aldı." / "Martı pusulayı aldı. Martılar pusula kullanmaz."
- Övgüler/rapor: tutanak dili + espri ("Hortlak Müdavimi: Ayşe — 3 kez bayıldı. Tebrik edilmez.").
- Her metin oyunun dünyasından konuşur (telgraf, tutanak, müdürlük notu). İngilizce versiyon birebir çeviri değil, aynı tonda yeniden yazılır (dry British-ish bureaucratic humour, telegram "STOP").
- Renk körlüğü dostu: yakıt kritikliği sadece renkle değil ibre konumu + titreşim + ses ile de anlatılır.
