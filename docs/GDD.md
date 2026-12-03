# FENER BEKÇİLERİ — Oyun Tasarım Dokümanı (GDD)

> 1–4 kişilik, internetten arkadaşlarla oynanan, fizik komedili, hafif korku tadında **friendslop co-op** oyunu.
> Motor: Unity 6.3 (6000.3.12f1), URP, Input System (yeni), Netcode for GameObjects 2.14 + Unity Transport 2.7 + Unity Multiplayer Services 2.5 (Relay davet kodu).
> **Hiçbir 3. parti varlık / paket yok.** Bütün modeller, malzemeler, sesler kodla üretilir ve `Assets/Game/...` altına GERÇEK asset dosyası olarak kaydedilir.
> Oyun içi dil: **Türkçe**. Kod dili: İngilizce (namespace `Fener.*`).

---

## 1. Fikir (Pitch)

Fırtınalı, sisli bir adada eski bir deniz feneri var. Siz yeni işe alınan, beceriksiz fener bekçilerisiniz. Her gece **şafak sökene kadar fenerin ışığını yanık tutmalısınız**. Fenerin yakıtı sürekli azalır; adaya dağılmış yakıt bidonlarını ve varillerini taşıyıp doldurmanız, bozulan makineleri tamir etmeniz, karaya vuran batık yükünü toplayıp para kazanmanız gerekir.

Sisin içinde **Sis Hortlakları** dolaşır: **ışık onları dondurur**, karanlıkta yaklaşırlar. Martılar elinizdeki şeyleri çalar, yengeçler bacağınızı kıstırıp sizi yere serer, dev dalgalar kıyıdakileri savurur. Fener sönerken yanından gemi geçerse gemi kayalara çarpar — bu felakettir ama kıyıya değerli enkaz da vurur (risk/ödül).

Ölenler **hayalet** olur: uçar, eşyaları itebilir, arkadaşlarına işaret koyabilir, korkutabilir ve fenerdeki **Ruh Çanı** çalınınca geri döner. Kimse sıkılarak beklemez.

## 2. Araştırmadan çıkan kurallar (beğenilen / beğenilmeyen → bizim çözümümüz)

| Oyuncuların şikâyeti | Bizim "anti" çözümümüz |
|---|---|
| Bağlantı kurmak zor, port açmak gerekiyor | **6 haneli davet kodu** (Unity Relay). Yedek: IP ile bağlan. Bağlantı/yükleme durumu ekranda açıkça yazar. |
| Sadece host'un ilerlemesi kaydediliyor / kayıt bozuluyor | Her oyuncunun **kendi yerel profili** (şapka, renk, istatistik, açılan kozmetikler) `persistentDataPath/profile.json`. Koşu (run) kısa ve geçici, kaybedilecek dev dünya kaydı yok. |
| Ölünce izlemek çok sıkıcı | **Hayalet modu**: uçma, eşya itme (bekleme süreli), işaret (ping), "BÖ!" (küçük düşmanları ürkütür), ölen sayısı arttıkça güç artar. **Ruh Çanı** ile gece içinde dirilme. |
| Tek kişilik oyun kötü / ölçekleme bozuk | Her şey oyuncu sayısına göre tablo ile ölçeklenir (yakıt tüketimi, kota, düşman sayısı, eşya yoğunluğu). Solo oyuncuya **Fener Kuşu** (küçük yardımcı martı-drone: yolu aydınlatır). |
| Düşmanlar haksız, uyarısız tek atış | Her tehdidin **ses + görsel uyarısı** var (fısıltı, parlayan gözler, korna, dalga köpüğü) ve **karşı hamlesi** var (ışık tutmak, itmek, kaçmak). Uyarısız tek atış yok. |
| Mekanikler anlaşılmıyor, wiki lazım | Ekranda her zaman: yakıt barı, kalan süre, gece kotası. Bakılan her şeyin altında **Türkçe etkileşim ipucu** ("[E] Taşı", "[E basılı tut] Tamir et"). Kulübede **Bekçi Defteri** (keşfedilenler dolar). |
| Tek hatada her şey gidiyor | Gece başarısız olursa: o gecenin kazancının **%50'si korunur**, sadece 1 **ihtar** alırsınız. 3 ihtarda koşu biter, kozmetikler kalır. |
| Sonradan katılamıyorum | **İstediğin an katıl**: kulübede (hub) direkt, gece sırasında katılan kulübe kapısında doğar. |
| Yabancılar trolluyor | Sadece davet kodu/IP (açık lobi yok). Host'un **at (kick)** butonu. |
| Biri taşıyor, diğerleri boş | Ağır variller **2 kişi** ile rahat taşınır (tek kişi yavaşça yuvarlar). Bazı tamirler 2 kişi ile 2 kat hızlı. Para ve yükseltmeler **ortak**. |
| İçerik çabuk bitiyor | Her gece rastgele tohum (seed) ile eşya/enkaz/olay yerleşimi, **gece değiştiricileri** (her başarılı gecenin sonunda 3'ten 1 seç), 5 gecelik "sezon", artan kota, yeni olaylar gece ilerledikçe açılır. |
| Grind / ilerleme yok | Hafif meta: başarılar ile açılan **şapkalar ve renkler** (güç vermez). |

Beğenilenler (koyuyoruz): **yakınlık sesli sohbeti** (proximity voice, ağızlar sesle oynar), **fizik/ragdoll komedisi**, komik ölümler, korku + kahkaha, kısa (10–12 dk) geceler, ortak hedef, ucuz donanımda çalışma, emote'lar.

## 3. Oyun döngüsü

```
Ana Menü ─(Host / Kodla Katıl / IP ile Katıl)─► ADA sahnesi
   KULÜBE (gün batımı, hub) ── herkes hazır olunca / host "Vardiyayı Başlat" çanını çalar
      ▼
   GECE (varsayılan 10 dk gerçek zaman = 22:00 → 06:00)
      - Fener yakıtı azalır, yakıt taşı & doldur
      - Arızalar çıkar → tamir et
      - Enkaz / değerli eşya topla → iskeledeki "Teslim Sandığı"na koy → para
      - Gemiler geçer → fener yanıyorsa bonus para
      - Tehditler: Sis Hortlakları, martılar, yengeçler, dev dalga
      ▼
   ŞAFAK (06:00) → SONUÇ EKRANI (kazanç, kota tuttu mu, en komik istatistikler)
      - Kota tuttu ve fener yanık → başarılı: 3 değiştiriciden 1'ini seç, dükkândan alışveriş
      - Başarısız (fener 20 sn kesintisiz söndü veya herkes hayalet veya kota tutmadı) → ihtar +1, kazancın %50'si kalır
      ▼
   KULÜBE'ye dön → sonraki gece (kota artar). 5. geceyi tamamlayınca "Sezon tamamlandı" ekranı, sonra sonsuz mod.
   3 ihtar → "Kovuldunuz!" ekranı → kulübeye sıfırdan başla (kozmetikler kalır).
```

### ÇEKİRDEK DÖNGÜ v3 — "GEMİ GELİYOR" (publisher onayı 2026-11-26 — BAĞLAYICI, aşağıdaki eski kuralları GEÇERSİZ kılar)
Sorun (publisher): bakım işleri hep aynı → 5. gecede de aynı bidonu aynı yoldan taşımak angarya; döngü sığ. Çözüm dört parça:

**1) Gecenin bir yayı var: gemi bütün gece yaklaşır.**
- Gece = **20 dk** gerçek zaman (22:00 → 06:00; Gece 3 = 25 dk). Posta gemisi gecenin BAŞINDA ufukta belirir (ışığı + dumanı görünür), rotası boyunca yavaşça yaklaşır, **~16. dakikada (≈04:25) kayalık geçidinden geçer** = gecenin finali. Son ~4 dk: rahatlama + son kota koşusu + şafak.
- HUD/Yapılacaklar: "Posta gemisi yaklaşıyor — 04:30" + ufukta gemiye doğru küçük işaret. Gemi 3 aşamada haber verir: belirir (22:00), yarı yol (≈01:30, telgraf), son yaklaşma (60 sn kala korna + telgraf).
- Geçiş penceresi (~40 sn): fener yanık + ışın dönüyor + (sis varsa) düdük çalıyor. Başarı = büyük ödül; çarparsa gece başarısız (+1 ihtar, aynı gece tekrar — ilke D).
- Eski "00:30–04:30 rastgele" kuralı İPTAL. Küçük bonus gemiler kalır (gece içinde 2–4 tane, ritim için).

**2) Her angaryanın bir kurtuluşu var: istasyon kurulumları (İSTASYON KURULUM NOKTALARI bölümü).**
- Akış: şafakta dükkândan kurulum KİTİ alınır (takım kasasından) → kit, parçaları fizikli sandık(lar) hâlinde ambarın önüne gelir → sonraki gece ekip parçaları taşıyıp kazık noktalarına takar → o iş artık kendiliğinden olur.
- Kit fiyatları (ilk ayar, playtest ile değişir): Yağlayıcı 200 · Otomatik Sis Düdüğü 250 · Yakıt Boru Hattı 300 · Araba Rayı 300 · Kule Vinci 350 · Jeneratör + Lamba Hattı 400. Dünyada bulunan yedek parça (ambar rafı, enkaz sandığı, kaya kırma) bir kitin 1 parçasını bedava yapar.
- Kurulum yarım kalırsa sonraki geceye kalır (parça yerinde durur). Kurulanlar sezon boyu kalıcı; 3 ihtarla sezon sıfırlanınca kurulumlar da sıfırlanır.
- Hiçbir kurulum işi TAMAMEN yok etmez, şekil değiştirir (ör. boru hattı → yakıtı yokuş yukarı taşımak biter ama ambardaki büyük depoyu doldurmak sürer; jeneratör de yakıt ister).

**3) Her gece yeni bir dert gelir (otomatikleşen işin yerini alır) — SEZON = 3 GECE (publisher kararı 2026-11-26; eski 5 gecelik SEZON EĞRİSİ İPTAL):**
| Gece | Süre | Yeni dert | Kurtuluş |
|---|---|---|---|
| 1 | 20 dk | Yakıt + dişli + cam (ilk gece rehberi), 1 posta gemisi. Gece ortasında telgraf: "Ambarda boru parçaları bulundu" → İLK KURULUM (boru hattı) bedava parçalarla öğretilir. | Boru hattı (öğretici, bedava) |
| 2 | 20 dk | SİS: gemi geçerken düdük elle çalınmalı + SİS DALGASI + kaya düşmesi (ambar yolu kapanır → bodrum, kazma); telgraf görevleri | Otomatik düdük / Yağlayıcı / Vinç |
| 3 | 25 dk | Final: FIRTINA + SOĞUK (soğuk barı sadece denizde ve fırtınada → şömine, balta + ağaç kesme; yağmur ateşi söndürür) + İKİ posta gemisi (farklı yönlerden, ~2 dk arayla) | Jeneratör + lambalı yollar / Ray |
Şafakta sezon sonu mektubu → SONSUZ MOD (dertler karışık gelir, kota artmaya devam eder, kurulumlar kalır).
**DEMO = 1 uzun gece:** Gece 1 + küçük bir sis dalgası (tadımlık) + boru hattı kurulumu + posta gemisi finali → Demo Sonu mektubu. Demo tüm döngüyü (hazırlık → kurulum → gemi finali) tek gecede gösterir.

**5 GECE ÖNERİSİ (publisher kararı 2026-11-27: ÖNCE 3 GECEYİ BİTİR (M3 + M4), SONRA 5'E ÇIKAR — 4. ve 5. gece aşağıdaki içerikle M5/M6 olarak eklenecek):** 1 (20 dk) öğrenme + boru · 2 (20 dk) sis + kaya + bodrum · 3 (25 dk) fırtına + soğuk + şömine/ağaç · 4 (25 dk) **AY TUTULMASI / "Kör Gece"**: ay söner, ada zifiri karanlık, hortlak istilası; fener + kamp ateşi + jeneratör lambalı yollar hayati; telsiz kulübesi keşfi (kayıp gemiden SOS → enkaz avı, değerli eşya bolluğu) · 5 (25 dk) **BÜYÜK FİNAL**: amiral gemisi (iki posta gemisi + büyük gemi), dev dalga + sis dalgası + fırtına sırayla, tüm istasyon devrede, kurulumlar arıza verir; şafakta sezon sonu mektubu → sonsuz mod. Toplam ≈ 115 dk + başarısız gece tekrarları ≈ 2 saat+. Kilometre taşları: M4 = Gece 3, M5 = Gece 4, M6 = Gece 5 + final.

**KAMP ATEŞİ — ilk geceden itibaren oyunda (publisher, 2026-11-26):** kulübenin önünde, gece başında yanar. Gecenin hazırlık anının ve sakin pencerelerin toplanma yeri (saçmalama alanı, ilke E'deki "slop time"). Yerdeki dal/odunla beslenir (atılan odun alev çıkarır); ışık çevresi hortlakları dondurur = küçük güvenli bölge; yanında durmak ısıtır (Gece 3 soğuğunda hayati). Sönerse tekrar yakmak için odun + birkaç sn [E]. Fırtınada yağmur söndürebilir.

**4) İşler karar ve iş birliği ister.**
- Uzak kumsaldaki değerli enkaz (kota) ↔ feneri beklemek: ekip bölünür = risk. Gemi yaklaştıkça herkesi fenere çeken çekim artar → doğal "toplanma anı".
- Yeni işlerin çoğu İKİ KİŞİLİK ve sakar: kit parçaları (uzun boru = 2 kişi), mercek, vinç kolu, varil arabada denge. Hedef: angarya değil "klip anı" (ilke B).
- Solo: iki kişilik parçalar solo'da tek kişiyle yavaş taşınabilir (sürükleme); Bekçi Kuşu küçük bakım yapar. 4 kişi: daha çok gemi/olay, kota yüksek.
- Bakım bütçesi (ilke C ölçütü korunur): gecenin en fazla ~%30'u bakım; Gece 3'ten sonra kurulumlarla ~%15'e iner, boşalan zaman yeni dertlere + keşfe + saçmalamaya gider.

**2b) PARÇA PARÇA SATIN ALMA (publisher kararı 2026-11-27 — 2) maddesindeki "tam kit"in yerine geçer):** kurulumlar dükkândan PARÇA PARÇA alınır; ilk geceden tek seferde otomasyon YOK. Boru hattı: Kısa Boru 50 · Uzun Boru 100 (3 kısa + 2 uzun = 350). Mancınık: Çatı 120 · Kol 100 · Ağ 80. Sonraki kurulumlar da aynı mantık. Her sipariş ambar önüne tek parça (küçük sandık) getirir. Gece 1 öğretici: telgraf "ambarda bir boru parçası bulundu" → SADECE 1 bedava kısa boru (takmayı öğretir); kalanı şafakta dükkândan. Böylece boru hattı birkaç gecede tamamlanır, ilerleme hissedilir. Demo: 1–2 parça takılır, tamamlanmış hat yok (tekrar gecesinde kasayla devam).

**5) Gözle görülen ilerleme (publisher onayı 2026-11-26; ref. "How They Built the Pyramids" tepe çubuğu):** HUD'da küçük kâğıt "İSTASYON" göstergesi (ör. "İstasyon: 3/9 kurulum") + ada gece gece görünür biçimde değişir (akan yakıt borusu, yanan yol lambaları, fenerde yeni parçalar). İlk gece ile son gecenin ekran görüntüsü yan yana konunca fark bariz olmalı. Vardiya raporunda "Bu gece kurulanlar".

**6) Her angaryanın İKİ çözümü: düzgün ↔ ABSÜRT (publisher onayı 2026-11-26 — oyunu farklılaştıran "klip" mekaniği):** düzgün olan pahalı/yavaş kurulur ama güvenilir; absürt olan ucuz/hızlı ama riskli ve komik (fizik!). Ekip seçer (tartışma = sosyal an).
- Yakıt: Boru hattı ↔ **VARİL MANCINIĞI** (ambar yanından kayalığa varil fırlatır; tutarsa yakıt ağzının yanındaki ağa düşer, tutmazsa denize/birinin kafasına; nişan kolu iki kişilik).
- Kayalığa çıkış / taşıma: Kule vinci ↔ **ZİPLİNE / İNSAN SAPANI** (oyuncu kendini kayalığa fırlatır; eşya taşırken kırılma riski).
- Sis düdüğü: Otomatik düdük ↔ **MARTI DÜDÜĞÜ** (yemle beslenen martı düdüğü çalar; bazen düdüğü kaçırır).
- Yollar: Jeneratör + lambalar ↔ **FENER FİŞEĞİ RAMPASI** (ucuz, kısa süreli aydınlatma, havai fişek kazaları).
- Yük: Araba rayı ↔ **YOKUŞ KIZAĞI** (raysız, hızlı, devrilir).
Her ikilinin fiyat/risk ayarı playtest ile yapılır; ikisi aynı anda kurulabilir.

**7) "Idle'a dönmesin" kuralı (publisher sorusu 2026-11-26):** otomasyon bakımı KALDIRMAZ, şeklini değiştirir. Kurulumlar arada BOZULUR ve uyarılıdır (fırtına boru eklemini koparır → yakıt fışkırır, kaygan; martı mancınık ipini çalar; jeneratör tıkanır) → kurduğun şeyi korumak yeni görev olur. Her gece yeni dert + gemi finali + kota ön planda kalır. Sonsuz modda tam istasyon "çok rahat" olmasın: olay yoğunluğu ve kurulum arızaları artar. Ölçüt: hiçbir gecede oyuncu 60 sn'den uzun "yapacak bir şey yok" hissetmez.

**8) OLAY YÖNETMENİ + SAKİN PENCERELER (publisher 2026-11-27 — BAĞLAYICI):** Görevler peş peşe gelip oyuncuyu boğmaz; arkadaşlarla saçmalama (friendslop) alanı kalır. Tek bir `EventDirector` (sunucu) TÜM talepleri planlar: arızalar (dişli/cam/sızıntı), telgraf görevleri, kaya düşmesi, sis dalgası, fırtına zirveleri, kurulum uyarıları (yağ azaldı, yay boşaldı, halat yıprandı), martı/şimşek vb. Kurallar: (a) aynı anda en fazla 1 BÜYÜK talep (olay/kriz) + en fazla 1 küçük bakım; (b) bir talep bitince en az ~60–90 sn SAKİN PENCERE (yeni zorunlu talep yok; kamp ateşi, şiş, mancınık, salıncak zamanı); (c) her gecede 2–3 planlı "toplanma anı" (gece başı kamp ateşi, gemi finali öncesi); (d) gemi finalinden önceki ~2 dk yeni arıza açılmaz (final temiz okunsun); (e) yoğunluk oyuncu sayısıyla ölçeklenir (solo seyrek, 4 kişi daha sık ama kural a–b geçerli); (f) bekleyen talepler kuyruğa girer, düşmez. Ölçüt: bir oyuncu bir işi yaparken başka acil iş "patlamaz" (uyarılı gelir, süresi uzun).
**9) BÜTÜNLÜK (ilke A'nın uygulaması):** her sistem en az bir başkasını besler — örn. odun (ağaç/dal) → kamp ateşi + şömine (soğuk) ; şiş (kamp ateşi) → stamina + ısınma + martı düdüğü yemi ; kazma (bodrum) → kaya → değerli eşya + yol ; akçe (eşya) → parça → kurulum → bakım ihtiyacı (yağ, yay, halat, jeneratör yakıtı) → yakıt/odun ihtiyacı ; vinç/zipline → kumsal enkazına hızlı erişim → kota ; jeneratör lambaları → hortlak güvenli yollar → gece taşımacılığı. Her yeni özellik bu zincire bağlanmadan eklenmez.

**Uygulama sırası (agent'lar için kilometre taşları):**
- M1 — Gemi yayı + 3 gecelik sezon: gece 20/20/25 dk, gemi yaklaşma rotası + 3 aşamalı haber + HUD işareti + final geçiş (mevcut PostShip sistemi üzerine); sezon 3 gece + sonsuz mod; demo = 1 gece (Demo.LastNight). Ölçüt: 2P testte gemi 22:00'da görünür, ≈04:25'te geçer.
- M2 — KAMP ATEŞİ (ilk geceden) + dal/odun toplama + kurulum altyapısı: kit satın alma → parça sandığı → kazık noktası (tebeşir taslak + tabela "0/5") → takma [E] → kurulum durumu (ağda, sezon boyu kalıcı). İlk kurulum: YAKIT BORU HATTI (Gece 1 öğretici) + ilk absürt seçenek VARİL MANCINIĞI + İSTASYON ilerleme göstergesi. (M3: vinç↔zipline, düdük↔martı; M4: jeneratör↔fişek rampası, ray↔kızak.)
- M3 — Gece 2: elle sis düdüğü görevi + Otomatik Düdük + Yağlayıcı + Vinç; sis dalgası + kaya düşmesi + bodrum/kazma.
- M4 — Gece 3: fırtına + soğuk + şömine + balta/ağaç + Jeneratör/lambalar + Ray + iki gemi; sonsuz mod dengesi.
- C listesinin geri kalanı (kapılar, bulutlar, dal/odun, yemişler, keşif evleri, salıncak) bu taşlara yerleştirilir; her biri "neyi besliyor?" sorusunu cevaplar (ilke A).

### Fener (Lighthouse) sistemi
- `fuel` 0–100. Tüketim: `baseDrain` (oyuncu sayısına göre) × değiştirici çarpanı. Sızıntı arızası varken ×2.
- Fener kulesinin dibinde **Yakıt Ağzı** (FuelIntake): bidonu/varili yaklaştırıp [E] → yakıt eklenir, kap boşalır (boş bidon tekrar bulunabilir hale gelmez; yok olur).
- Fener ışığı: tepede dönen büyük spot ışık + hacimsel görünen ışın konisi. Yakıt 0 → ışık söner, `outTimer` sayar; 20 sn kesintisiz sönük → gece başarısız.
- Işık ışını Sis Hortlaklarını donduruyor (ışın konisinin içinde kalanlar).

### Arızalar (Breakdowns) — gece boyunca rastgele, aynı anda en fazla 2
1. **Dişli Sıkıştı** (fener tepesi, lamba odası): ışın dönmez (hortlak dondurmaz). [E basılı tut] kolu çevir 6 sn (2 kişi → 3 sn).
2. **Cam İsli** (lamba odası): ışık %50 sönük. [E basılı tut] sil 4 sn.
3. **Boru Sızıntısı** (kule dibi): yakıt 2 kat hızlı akar, yerde yakıt birikintisi (kaygan!). İngiliz anahtarı elinde iken [E basılı tut] 3 sn; anahtarsız 8 sn.
4. **Sis Düdüğü Bozuk** (iskele): gemilere uyarı yok → gemi kazası riski artar. [E basılı tut] 5 sn.

Kuleye spiral merdiven ile çıkılır (veya kule içinde iç merdiven); tepe: lamba odası + dış balkon.

### TASARIM İLKELERİ (publisher, 2026-11-21 — BAĞLAYICI)
**A) Sığ olmayacak — görevler birbirine BAĞLI (zincir/ekonomi, R.E.P.O./PEAK hissi):** Hiçbir görev tek başına kopuk durmaz; her eylem başka bir şeyi açar ya da besler. Örnek zincirler:
- Posta gemisi ← fener yanık (yakıt) + ışın dönüyor (dişli) + sis düdüğü sağlam + cam temiz → hepsi gece boyunca bakım ister.
- Kaya düşmesi ambar yolunu kapatır → ambardaki yakıt varillerine ulaşmak için bodrumdan KAZMA → bodrum kapağı/lambası → kayayı kır (bazen içinden değerli eşya) → yük arabasıyla varilleri fenere.
- Fırtına → soğuk → bodrumdan BALTA → ağaç kes → odun → şömine/kamp ateşi → ısın; yağmur ateşi söndürür → tekrar odun.
- Enkaz sandığı ← anahtar lamba odasında ← lamba odasına çıkarken arıza; sandıktan çıkan eşyalar kotaya.
- Telgraf ödülleri akçe yanında bazen ALET/YÜKSELTME verir (ör. ekstra fişek, yağ şişesi = bir arızayı anında tamir) → sonraki görevleri kolaylaştırır.
- Kota akçesi → dükkân yükseltmeleri → sonraki gecelerin zor olaylarına hazırlık (sezon eğrisi).
Kural: her yeni özellik eklenirken "bu neyi besliyor / neye ihtiyaç duyuyor?" sorusu yazılı cevaplanır.

**B) Komik mekanikler AI-slop durmayacak, gerçekten güldürecek ("klip anı" testi):** Her komedi mekaniği (omuz atma, sprint çarpma, araba devrilme, salıncaktan uçma, alet fırlatma, titreme, eşya kırılma) için abartılı ama okunaklı geri bildirim zorunlu: güçlü fizik tepkisi (savrulma/yuvarlanma), zamanlaması iyi ses (oof, tahta çatırtısı, cam), kısa kamera sarsıntısı, kurbanın kafasında yıldızlar/ufak yazı, vardiya raporunda adı geçen ödül ("Gecenin Tokatçısı"). Sıkıcı/tekdüze tepki yok (varyasyonlu ses + rastgele savrulma). QA bu mekanikleri iki oyunculu testte kaydedip (ekran görüntüsü dizisi) "bir arkadaş grubu bunu klipler mi?" sorusuyla değerlendirir; gerekirse ayar turu yapılır (publisher: "gerekirse hak yiyin").

**C) MEKİK DOKUMA YOK (publisher solo testi, 2026-11-21 — en önemli düzeltme):** Oyuncu sürekli yakıt ağzı ↔ dişli ↔ iskeledeki sis düdüğü arasında koşturuyor; oyun "bakım speedrun'ı"na dönmüş, özellikle solo'da bayıyor. Kural: bakım işleri oyunun ARKA PLANI olsun, ön planı olaylar/keşif/komedi. Yapılacaklar:
- Bakım sıklığını ciddi düşür: yakıt deposu dolunca uzun süre yetsin (gece boyunca 3–4 dolum, 10 değil); arızalar daha seyrek ve önceden uyarılı (ör. "dişli gıcırdıyor — 60 sn içinde sıkışacak") → oyuncu planlar, panikle koşmaz.
- Bakım noktalarını grupla: sis düdüğü iskeleden fenerin dibine/yakınına taşınsın; yakıt ağzı + boru + düdük aynı alanda → tek ziyarette birden fazla iş.
- "Bir kere yap, rahatla" yükseltmeleri: yağlı dişli (sıkışmaz), büyük depo, yakıt borusu hattı (ambardan fenere boru → varilleri taşımaya gerek kalmaz, telgrafla açılır), otomatik sis düdüğü. Dükkân/telgraf ödülleri bunları açar → ilerleme hissi.
- Ön plana: keşif (evler, bodrum), zincir görevler, olaylar (kaya, fırtına, sis dalgası), değerli eşya avı, yük arabası ve komedi; gece haritasında "farklı yerlere farklı sebeplerle" gidilsin.
- Solo'da Bekçi Kuşu küçük bakım yapsın (camı siler / düdüğü öttürür).
- Ölçüt: bir gecede oyuncu zamanının en fazla ~%30'u bakım, gerisi olay/keşif/eşya/sosyal.

**E) PLAN B — ÇEKİRDEK DÖNGÜ v2 (publisher kararı: ŞİMDİ YAPILMAYACAK; publisher "Plan B'ye geç" derse uygulanır. Şimdilik mevcut yoldan devam: C/D + onaylı liste):** Sorun: gece = yakıt/çark/düdük bakımı + üstüne yığılan görevler → hem tekrar hem yoğunluk; arkadaşlara "saçmalama" (şaplak, araba, salıncak) vakti kalmıyor. Yeni görev EKLEMEK tek başına çözmez, yığılmayı artırır. Döngü yeniden kurulur:
- ANA FİİL = "ADA AVI" (R.E.P.O. modeli): gece boyunca ekip adayı/evleri/enkazı/bodrumu/mağaraları gezip kırılgan değerli eşya bulur ve dikkatlice (fizik komedisiyle) Teslim Sandığı'na taşır. Kota bundan gelir. Eşya yerleri her gece farklı; evler/kilitli sandıklar/kaya arkası = keşif.
- FENER = ÜS / "ekstraksiyon": bakım minimal (gece başı depoyu doldur, gece ortası 1 kez daha; arızalar seyrek ve uyarılı). Fener yanık olduğu sürece hortlaklar ışık alanında donar → fener, ekibin güvenli dönüş noktası.
- GECENİN RİTMİ (dalga dalga): 22:00 hazırlık (birlikte, kulübe/kamp ateşi) → 22:30–01:00 av (dağılma) → 01:00 KRİZ 1 (sis dalgası/kaya/fırtına) → sakin pencere → 03:00 POSTA GEMİSİ (herkes fenerde toplanır, büyük an) → av → 05:00 son koşu → 06:00 rapor. Olay yöneticisi aynı anda en fazla 1 büyük talep açar.
- SAÇMALAMA ALANI ("slop time") bilinçli olarak verilir: hazırlık ve sakin pencerelerde zaman baskısı düşük; fizik oyuncakları (araba, salıncak, şaplak, alet fırlatma, kamp ateşi, selfie) bu anlarda kullanılır; vardiya raporu komik ödüllerle bu anları ödüllendirir.
- Bakım işleri tamamen silinmez; "ara sıra kriz" olur, "sürekli angarya" olmaz.
- Ölçüt: oyuncu zamanının ~%50'si av/keşif, ~%20 kriz/olay, ~%15 bakım, ~%15 serbest/saçmalama.

**D) GECE BAŞARISIZ OLUNCA (publisher, 2026-11-21):** Şu an başarısız gece (herkes bayıldı / fener söndü / kota / posta gemisi) +1 ihtar verip SONRAKİ geceye geçiyor (2. gecede ölüp 3. geceye atlandı) — bu YANLIŞ. Yeni kural: başarısız gece → +1 İhtar + AYNI GECE TEKRAR oynanır (gece numarası ilerlemez, kota aynı, kazancın %50'si kasada kalır). 3 ihtar → "Kovuldunuz!" → sezon 1. geceden yeniden. Başarılı gece → sonraki gece.

### İSTASYON KURULUM NOKTALARI (publisher sorusu "nereye bağlayacağız?" — stüdyo tasarımı, 2026-11-22)
Adada kurulum yerleri baştan görünür: tebeşirle çizilmiş taslak + kazık/ip + küçük tabela ("Boru hattı — 0/5 parça"). Parçalar fizikli eşyadır (taşınır, düşer, iki kişilik olanlar var); yerine getirilip [E] ile anahtarla sıkıştırılır (bazıları 2 kişi).
1. **YAKIT BORU HATTI — Ambar (doğu) → Fener yakıt ağzı (kuzey kayalık):** patika boyunca 5 kazık noktası; her birine boru parçası takılır. Tamamlanınca ambardaki BÜYÜK DEPO'ya dökülen yakıt fenere kendiliğinden akar → varilleri yokuş yukarı taşıma biter. (Depoyu doldurmak hâlâ iş, ama ambar = kulübeye yakın, toplanma noktası.)
2. **KULE VİNCİ — Fener kayalığının kenarı ↔ aşağıdaki Enkaz/kuzey kumsalı:** kayalık kenarına vinç + makara kurulur; aşağıdaki platforma konan varil/sandık/enkaz eşyası iki kişinin kol çevirmesiyle yukarı çekilir (komik: halat sallanır, yük çarpar, arada biri platforma binip "asansör" yapar). Spiral merdiven/yokuş yerine kısa yol.
3. **JENERATÖR + LAMBA HATTI — Jeneratör ambarda, lambalar patikalarda:** ambara jeneratör kurulur (yakıt yer); patikalardaki boş direklere lamba başlığı takılır, kablo makarasıyla direkten direğe bağlanır. Yanan lamba çevresi hortlak dondurur → ADADA IŞIKLI GÜVENLİ YOLLAR (kulübe ↔ iskele ↔ ambar ↔ fener). Jeneratörün yakıtı biterse yollar kararır (gerilim).
4. **ARABA RAYI — Ambar ↔ Fener kayalığının dibi (vincin altına):** ray parçaları döşenir; yük arabası raya oturunca hızlı gider ve devrilmez (ama rayın sonunda tampon yoksa uçar — komedi).
5. **OTOMATİK SİS DÜDÜĞÜ — İskele/fener dibi:** saat mekanizması + körük parçaları → düdük kendiliğinden çalar, "düdük bozuk" arızası biter.
6. **YAĞLAYICI — Lamba odası dişlisi:** yağ haznesi + boru → dişli sıkışması çok seyrekleşir.
Parçaların kaynağı: ambar rafları/bodrum (her gece birkaç), enkaz sandıkları, kaya kırma ödülü, telgraf ödülleri, dükkân ("parça sandığı" satın al). Kurulan her şey sezon boyunca kalıcıdır; vardiya raporunda "Bu gece kurulanlar" satırı. Sezon eğrisi: Gece 1 elle; Gece 2'den itibaren kurulum noktaları açılır; Gece 5'te tam istasyon.

### SEZON EĞRİSİ (publisher fikri, 2026-11-20 — Perşembe uygulanacak)
Kural: sezon = 5 gece; 3 ihtar yemeden 5. geceyi bitir (challenge). Oyuncu 3. gecede "otopilota" geçer → her gece yeni bir şey getirir:
1. **Gece 1 — Öğrenme:** ilk gece rehberi, sakin, tek hortlak, posta gemisi.
2. **Gece 2 — Alışma:** telgraf görevleri başlar, gemi trafiği artar.
3. **Gece 3 — İlk kriz (demo sonu):** ilk SİS DALGASI + ilk ada olayı (kaya düşmesi → bodrumdan kazma).
4. **Gece 4 — Fırtına:** fırtına (rüzgâr, şimşek, devrilen ağaç, büyük dalgalar) + daha sık arıza.
5. **Gece 5 — Final:** büyük sis dalgası + fırtına + iki posta gemisi; şafakta sezon sonu mektubu, Fok Kayalığı açılır (v1.0).
Sonsuz mod: olaylar rastgele karışır, kota artmaya devam eder.

### POSTA GEMİSİ (publisher onayı 2026-11-20 — gecenin ana hedefi)
- Her gece 1 Posta Gemisi, rastgele bir saatte (00:30–04:30) geçer. HUD'da ve Yapılacaklar'da geri sayım: "Posta gemisi 03:00'te." / "Mail ship at 03:00." + 60 sn kala telgraf + korna.
- Geçiş penceresinde (~40 sn) fener YANIK + ışın DÖNÜYOR olmalı (dişli sıkışık/söndü → tehlike). Sis düdüğü bozuksa risk artar.
- Başarı: büyük akçe ödülü + raporda "Posta gemisi: geçti". Başarısızlık: gemi kayalara çarpar (büyük sahne), enkaz kumsala vurur AMA gece BAŞARISIZ sayılır → +1 İhtar (kazancın %50'si yine korunur). Direkt 3 ihtar YOK.
- Diğer küçük gemiler bonus olarak kalır (aşağıda).

### Gemiler
- Gece boyunca 3–5 gemi ufukta (deniz üzerinde rota) geçer. Geçerken fener yanık ve dişli çalışıyor → +$ (ekranda "Gemi selamladı! +40$").
- Fener sönükse veya dişli sıkışıksa ve gemi kayalık bölgedeyse → **kaza**: büyük ses, gemi yan yatar, 4–8 değerli enkaz eşyası batı kumsalına vurur. Kazanın tek cezası o geminin selamlama bonusunun kaçmasıdır. (Risk/ödül: kazalar enkaz getirir!) Gece başarısızlığında verilen tek ceza +1 İhtar'dır.

### Ekonomi
- Değerli eşyalar (`ValuableItem`): şişe içinde mektup, porselen vazo, pirinç pusula, hazine sandığı (2 kişilik), kristal küre, eski saat, rom fıçısı, altın çan. Değer 15–250$.
- **Kırılganlık**: çarpışma hızına göre değer düşer: `value -= fragility * max(0, impactSpeed - 2)^2`; ekranda uçan kırmızı "-12$" yazısı. Değer %0'a inerse eşya kırılır (parçacık + ses).
- Teslim Sandığı (iskele): içine konan eşyanın değeri gece kazancına eklenir.
- Gece kotası: `quota = baseQuota * (1 + 0.35 * nightIndex) * playerScale`.
- Para ortak (team money). Dükkân (kulübe içinde tahta pano):
  - Büyük Fener Deposu (+25 max yakıt), Uzun Ömürlü Fener Pili (el feneri pili ×2), İşaret Fişeği Paketi (+2 fişek her gece başında), Sağlam Botlar (koşu +%15, kayma yok), Yağlı Dişliler (dişli arızası %40 az), Bekçi Kuşu (yardımcı her gece; solo'da bedava).
- Değiştiriciler (başarılı gece sonrası 3'ten 1 seç; kalıcı değil, sadece sonraki gece): **Ay Işığı** (daha aydınlık, kota −%15), **Düşük Yerçekimi** (zıplama ×2, eşyalar uçar), **Kaygan Kayalar**, **Martı İstilası** (martı ×3, kota −%20), **Cam Gibi** (kırılganlık ×2, değerler ×1.6), **Kalın Sis** (hortlak +2, kazanç ×1.5), **Fırtına** (dalga sık, yağmur), **Bol Yakıt** (yakıt ×1.5, kota +%20).

### Tehditler (hepsi uyarılı + karşı hamleli)
1. **Sis Hortlağı (FogWraith)**: uzun, ince, pelerinli, parlak iki gözü olan yarı saydam figür. Sadece **ışık almıyorken** hareket eder (el feneri konisi, fişek, fener ışını, kulübe lambası). Işık altında donar ve titrer (ses: cızırtı). Yaklaşırken fısıltı sesi (3D) gittikçe artar. Dokunursa oyuncu **bayılır → hayalet**. Kulübe ve kule içi güvenli bölge (giremez). Sayı: oyuncu sayısına ve geceye göre 1–5. Gece yarısından sonra +1.
2. **Martı (Seagull)**: elinde küçük eşya taşıyan oyuncuya dalar (önce "GAAK!" çığlığı + gölgesi), eşyayı alıp uçar ve adada bir yere bırakır. Vur/it ([LMB] boş elle tokat) → kaçar. Öldürmez.
3. **Yengeç (Crab)**: kumsalda dolaşır. Üstüne basılırsa/yaklaşılırsa çıtırtı uyarısı, 1 sn sonra kıstırır → oyuncu 2 sn **ragdoll** düşer, elindekini düşürür. Tekmelenince (yakından LMB) uçar.
4. **Dev Dalga (RogueWave)**: sis düdüğü benzeri derin korna sesi + ufukta beyaz köpük 5 sn önce; kıyı bölgesindeki (y < belirli yükseklik, kıyı tetik bölgesi) oyuncuları ve eşyaları iter, ragdoll yapar. Öldürmez.

### Hayalet (Ghost) modu
- Bayılan oyuncunun bedeni yerde kalır (ragdoll ceset, taşınabilir! komik). Oyuncu yarı saydam parlayan küçük bir ruh (kafası + şapkası, kuyruklu) olarak uçar (noclip değil, duvarlardan geçemez; hızlı uçar).
- Güçler: **İt** (LMB, 8 sn bekleme; önündeki fizik eşyasını iter), **İşaret** (Q, herkesin göreceği 6 sn'lik parlak ikon), **BÖ!** (RMB, 15 sn; yakındaki martı/yengeci kaçırır, hortlağı 2 sn dondurur). Ölen sayısı ≥2 iken bekleme süreleri yarıya iner.
- Hayaletlerin sesi canlılara **yankılı, boğuk** gelir (proximity voice'a low-pass + reverb). Hayaletler birbirini net duyar.
- **Dirilme**: hayalet lamba odasına gelir; canlı biri **Ruh Çanı**nda [E basılı tut] 4 sn → hayalet canlanır, fenerden 8 yakıt düşer. Gece başına oyuncu başı sınırsız ama yakıt maliyeti var.
- Herkes hayaletse → gece başarısız.

### Sosyal / komedi mekanikleri (v1.0, publisher kaydı 2026-11-20)
- **Banka oturma** (çalışıyor): bank ve sandalyelerde "[E] Otur"; bank başına 2 kişi, ağa senkron, kamera alçalır, etrafa bakılabilir; hareket tuşu / E ile kalkılır.
- **Fotoğraf modu (P)**: önden selfie kamerası, emote ile poz, `Resimler\Keep It Lit\`.
- **Koşarak omuz atma**, **alet fırlatma (G)**, emote'lar (Z/X/C).
- **El Arabası / Yük Arabası & kaya çarpma kaosu**: fizik tabanlı; içine birden fazla eşya/bidon (ve 2 binen arkadaş) yüklenir; 2 kişi iterek sürer. Kayaya/engele sert çarpınca devrilir, içindekiler saçılır; kırılgan eşyalar çarpma şiddetine göre değer kaybeder/kırılır. Harita dışına/zeminin altına düşen araba ve eşyalar için sınır kontrolü (en yakın geçerli zemine ışınla).
- **Kamp ateşi** (publisher, 2026-11-21): kulübe yakınında kumsal kenarında taşlarla çevrili prosedürel ateş çukuru + etrafında kütük oturaklar (oturulabilir). [E] Yak / Söndür (ağda senkron). Yanınca sıcak turuncu titreyen ışık, kıvılcım + duman parçacıkları, odun çıtırtısı döngüsü (3D ses). Sohbet/toplanma noktası; soğuk sistemiyle bağlı: yanındayken ısıtır, fırtınada yağmur söndürebilir, baltayla kesilen odunla beslenir (odun atınca daha uzun/büyük yanar).
- **2 kişilik salıncak** (kulübe yanında): oturulur, W/S ile sallanılır, ayaktaki oyuncu itebilir; çok sert itilince binenler komik şekilde fırlar.
- **Koşarak sert engele çarpma**: oyuncu sprintte kayaya/duvara düz çarparsa 1–1.5 sn geri savrulma + kısa baş dönmesi / "flop" (ragdoll). Ceza değil, komedi.

### Oyuncu ve fizik komedisi
- Birinci şahıs kamera (FOV 75, ayarlanabilir), kafa sallanması (kapatılabilir).
- Hareket: WASD, Shift koş (stamina), Space zıpla, Ctrl çömel. Rigidbody tabanlı kapsül (fizik itişmeleri, birbirini itebilme, düşme).
- **Ragdoll/Yere serilme**: yengeç, dalga, yüksekten düşme (>6 m), fiziksel eşya çarpması → 2 sn "flop": rigidbody rotasyon kilidi açılır, savrulur, sonra ayağa kalkar. Diğer oyuncular gövdeyi kollarını sallayarak devrilmiş görür.
- **Taşıma**: [E] ile bak + tut. Eşya önünde süzülerek yay (spring) ile tutulur, sallanır, duvara çarpar. [LMB basılı] → fırlatma gücü dolar, bırakınca fırlatır. [RMB] bırak. Hafif eşyalar envantere alınabilir ([E] ile değil, **küçük** eşyaları [F]... ) → BASİT TUT: Envanter 3 slot sadece **aletler** için (El Feneri, Fişek, İngiliz Anahtarı); taşınan fizik eşyası her zaman "eller"de.
- **İki kişilik taşıma**: ağır eşya (mass ≥ 40, `requiresTwo = true`) tek kişi tutunca sadece yerde sürüklenir (yavaş, yerde kalır); 2 kişi tutunca havalanır ve normal yürüme hızının %80'i ile taşınır.
- Emote'lar: Z el salla, X işaret et, C dans. Kafa üstünde nickname.
- Kozmetik: 8 renk (tulum rengi) + 8 şapka (Kasket, Bere, Kovboy, Korsan, Tavşan Kulağı, Trafik Konisi, Kaptan, Silindir). Yerel profilde saklanır, katılınca ağ üzerinden yayınlanır.

### Aletler (envanter slotları 1–3)
- **El Feneri** (Lantern): F aç/kapa; spot ışık konisi 25°/18 m; pil 120 sn (yükseltme ×2), kulübede veya fener dibinde otomatik şarj. Işık konisi hortlağı dondurur.
- **İşaret Fişeği** (Flare): LMB fırlat; 25 sn yanar, 9 m yarıçap kırmızı ışık, içindeki hortlaklar donar. Her gece başında oyuncu başı 1 (yükseltme ile +2 takım).
- **İngiliz Anahtarı** (Wrench): sızıntı tamiri hızlı; LMB ile vurma (yengeç/martı itme). Her gece kulübede 2 adet.

### Kontroller
| Tuş | Eylem |
|---|---|
| WASD / Fare | Hareket / Bakış |
| Shift / Space / Ctrl | Koş / Zıpla / Çömel |
| E | Etkileşim / Tut (basılı tutma gerektirenler) |
| LMB | Alet kullan / fırlat (basılı tut = güç) / tokat |
| RMB | Elindekini bırak |
| 1-2-3 / tekerlek | Alet slotu |
| F | El fenerini aç/kapa |
| Q | İşaret (ping) |
| V | Bas-konuş (Ayarlar'dan "Açık mikrofon" seçilebilir) |
| Z / X / C | Emote |
| Tab | Oyuncu listesi (host için At butonu) |
| Esc | Duraklatma menüsü (oyun durmaz): Ayarlar, Ana menüye dön |

## 4. Ölçekleme tablosu (playerCount 1..4)

| | 1 | 2 | 3 | 4 |
|---|---|---|---|---|
| Yakıt tüketimi /sn | 0.20 | 0.26 | 0.32 | 0.38 |
| Kota çarpanı | 0.6 | 1.0 | 1.35 | 1.7 |
| Hortlak sayısı (gece 1) | 1 | 1 | 2 | 2 |
| Değerli eşya sayısı | 10 | 14 | 18 | 22 |
| Yakıt bidonu sayısı | 8 | 10 | 12 | 14 |
| Bekçi Kuşu | bedava | yükseltme | yükseltme | yükseltme |
Temel kota (`baseQuota`) = 150$. Hepsi `GameBalance` ScriptableObject'te, Inspector'dan değiştirilebilir.

## 5. Ada yerleşimi (yaklaşık 220 m × 220 m, merkez 0,0)

- **Kuzey yüksek kayalık**: Deniz Feneri (z ≈ +70, y ≈ 12). Kırmızı-beyaz çizgili kule, ~22 m. Dipte kapı, Yakıt Ağzı, boru (sızıntı noktası). İçinde merdiven. Tepede lamba odası (Dişli kolu, Cam, Ruh Çanı), dış balkon korkuluğu.
- **Güney koy**: Bekçi Kulübesi (hub, spawn) + İskele + Teslim Sandığı + Sis Düdüğü + bağlı küçük kayık (dekor). Kulübe içinde: dükkân panosu, gardırop (kozmetik), Bekçi Defteri, soba, masalar, sandalye, aletlik rafı (her gece aletler burada doğar), Vardiya Çanı.
- **Doğu**: Eski Depo/Ambar (yakıt bidonu yoğun), çit, el arabası (fizikli, eşya taşınabilir!).
- **Batı**: Enkaz Kumsalı (gemi enkazı yarı gömülü dekor, değerli eşyalar, yengeçler).
- **Orta**: Çam ormanı, patika (çakıl yol), çalılar, büyük kayalar, eski kuyu, mezarlık köşesi (hafif korku dekoru).
- Ada çevresi deniz: dalgalı su shader'ı, köpük. Ada dışı görünmez duvar + "Deniz çok soğuk, geri dön" uyarısı; denize düşen → kıyıya sürüklenir (oyuncu biraz yavaşlar, ölmez).
- Spawn noktaları Hierarchy'de boş objeler: `SpawnPoints/Players`, `SpawnPoints/Fuel`, `SpawnPoints/Valuables`, `SpawnPoints/Wraiths`, `SpawnPoints/Crabs`, `ShipRoutes/...` → kullanıcı sahnede taşıyarak oynayabilir.

## 6. Görsel stil (GREYBOX DEĞİL)

- **Stilize low-poly, düz gölgeli (flat shading)**, sıcak/soğuk kontrast: gece lacivert-mor, fener ışığı sıcak sarı, hortlak gözleri camgöbeği, kulübe pencereleri turuncu.
- Bütün modeller kodla üretilmiş ama **detaylı**: birçok parçadan oluşur (ör. fener: kaide, çizgili gövde, pencereler, balkon + korkuluk, lamba odası camları, kubbe, paratoner; kulübe: taş temel, ahşap duvar tahtaları, çatı kiremit sıraları, baca, kapı, pencere çerçeveleri, saksılar). Çam ağaçları 3 varyasyon, kayalar 5 varyasyon (gürültüyle bozulmuş icosphere), çalılar, çimen öbekleri, çit, iskele tahtaları, kayık, variller, bidonlar, sandıklar, fener, fişek, anahtar, tüm değerli eşyalar, karakter (yuvarlak gövde, büyük gözler, ağız, eldivenler, botlar, şapkalar), hortlak, martı, yengeç, gemi.
- Malzemeler: URP Lit (düşük smoothness) + palet renkleri; özel shader'lar (elle yazılmış HLSL, Shader Graph yok): **Su** (vertex dalga + derinlik rengi + köpük + fresnel), **Işık Hüzmesi** (additive, yumuşak kenarlı koni, toz hissi), **Hayalet** (fresnel + saydam + titreme), **Gökyüzü** (gradyan + yıldızlar + ay) .
- Işık: gece = koyu mavi ambient + ay yönlü ışık (soğuk, zayıf) + exponential fog; kulübe = gün batımı turuncu-pembe. Post-processing (URP Volume): Bloom, Vignette, Color Adjustments, Tonemapping (ACES), Film Grain hafif. SSAO renderer feature.
- Parçacıklar: yağmur (Fırtına), deniz serpintisi, baca dumanı, ateş böcekleri, fener ışınında toz, eşya kırılma parçaları, hayalet izleri, dalga köpüğü.

## 7. Ses (hepsi kodla sentezlenen .wav)

SFX: adım (kum/ahşap/taş), zıplama, düşme/ragdoll "uff", eşya çarpma (ahşap/metal/cam), cam kırılma, para (kasa "çın"), yakıt dökme, kol çevirme (cırcır), silme, anahtar tıkırtısı, fişek ateşleme + cızırtı, el feneri tık, çan (vardiya, ruh), gemi kornası, sis düdüğü, dalga uyarı kornası, büyük dalga çarpması, hortlak fısıltısı (döngü) + ışıkta cızırtı + yakalama çığlığı, martı "gaak" + kanat, yengeç çıtırtı + kıstırma, hayalet "BÖ!", UI tık/hover, gece başlangıç stingi, şafak stingi, başarı/başarısız jingle.
Ambiyans döngüleri: okyanus dalgaları, rüzgâr, gece cırcır böcekleri, kulübe sobası çıtırtısı, yağmur.
Müzik: kulübe için sakin akordeon/org benzeri sentez döngü (~60 sn), gece için düşük gerilim drone.

## 8. Ağ (Netcode) mimarisi

- **Host-otoriter** (host = sunucu + istemci). NGO `NetworkManager` + `UnityTransport`.
- Bağlantı modları: (1) **Relay davet kodu** (`Unity.Services.Multiplayer` Session API: `CreateSessionAsync(new SessionOptions{MaxPlayers=4}.WithRelayNetwork())`, `JoinSessionByCodeAsync(code)`; önce `UnityServices.InitializeAsync()` + anonim giriş). Servisler kullanılamazsa (proje bulut'a bağlı değil) açık Türkçe hata + IP moduna yönlendirme. (2) **IP ile**: host 7777 portunu dinler, katılan IP yazar. (3) **Tek başına**: host gibi ama bağlantı yok.
- Oyuncu: `NetworkTransform` **owner-authoritative** (akıcı hareket), hız/pozisyon sahibinde. Ragdoll ve itilme: sunucu `ClientRpc` ile sahibine kuvvet uygulatır.
- Fizik eşyaları: **sunucu sahipli** Rigidbody + `NetworkRigidbody` + `NetworkTransform` (server authority, interpolasyonlu). Tutan oyuncu her fizik adımında "tutma hedefi"ni (kamera önü noktası) `ServerRpc` (unreliable, ~30 Hz) gönderir; sunucu yay kuvveti uygular. İki kişi tutunca kuvvetler toplanır. → Hafif gecikmeli, sallantılı taşıma = friendslop komedisi.
- Oyun durumu: `NightManager` (NetworkBehaviour, sahnede) `NetworkVariable`'lar: phase, nightIndex, timeOfNight, fuel, maxFuel, outTimer, teamMoney, nightEarnings, quota, strikes, activeModifier, ownedUpgrades (bitmask).
- Geç katılma: NGO zaten mevcut NetworkObject'leri senkronlar. Gece içinde katılan kulübede doğar.
- Sesli sohbet: kendi kodumuz, 3. parti yok. `Microphone` (16 kHz mono) → 20 ms çerçeveler → μ-law 8-bit sıkıştırma (veya 16 kHz → 8 kHz downsample + μ-law ≈ 64 kbps) → `CustomMessagingManager` unreliable → sunucu yakın oyunculara iletir → alıcıda jitter buffer + oyuncunun kafasındaki 3D `AudioSource` (logaritmik düşüş, 2–25 m, duvar arkasında low-pass). Konuşan oyuncunun ağzı genliğe göre açılır, kafa üstünde küçük hoparlör ikonu. Ayarlar: mikrofon seçimi, bas-konuş/açık mikrofon, mikrofon eşiği, ses seviyesi, oyuncu bazlı susturma (Tab listesi).

## 9. Klasör yapısı (Unity, `oyundeneme/Assets/Game/`)

```
Assets/Game/
  Scenes/            MainMenu.unity, Island.unity
  Scripts/
    Core/            GameBalance (SO), Bootstrap, Profile (yerel kayıt), Settings, Util
    Network/         ConnectionManager (Relay/IP), NetworkPrefabsRegistry, NetMessages
    Player/          PlayerController, PlayerLook, PlayerInteractor, PlayerCarry, PlayerRagdoll, PlayerHealth/Ghost, PlayerCosmetics, PlayerInventory, PlayerEmotes
    Voice/           VoiceCapture, VoiceCodec, VoiceNetwork, VoicePlayback
    Items/           Grabbable, ValuableItem, FuelContainer, ToolItem, Lantern, Flare, Wrench, Wheelbarrow
    Gameplay/        NightManager, Lighthouse, FuelIntake, Breakdown(s), ShipManager, Ship, DeliveryChest, Shop, Modifiers, SpawnDirector, ReviveBell, ShiftBell, SafeZone, RogueWave, OceanBounds
    AI/              FogWraith, Seagull, Crab, KeeperBird (solo yardımcı)
    UI/              MainMenuUI, HUD, InteractionPrompt, ResultsScreen, ShopUI, PauseMenu, SettingsUI, PlayerListUI, FloatingText, Nameplate
    Audio/           AudioManager, SfxLibrary (SO), AmbienceController, MusicController, FootstepSurface
    Visual/          LightBeam, DayNightLighting, WaterSurface, GhostVisual, Billboard, Wobble
    Editor/          Art/ (model & malzeme üretici), Audio/ (ses üretici), Build/ (sahne+prefab kurucu, build), menü komutları (Fener/...) — EditorWindow YOK
  Prefabs/           Player/, Items/, Enemies/, Environment/, Gameplay/, UI/, Network/
  Models/            *.asset (kodla üretilmiş Mesh'ler) — Environment/, Characters/, Items/, Props/
  Materials/         *.mat
  Shaders/           *.shader (HLSL)
  Textures/          üretilmiş png (gürültü, köpük, ikonlar)
  Audio/             SFX/, Ambience/, Music/ (*.wav)
  Settings/          GameBalance.asset, SfxLibrary.asset, URP Volume profilleri
  Fonts/             (gerekirse)
```

Kurallar:
- **EditorWindow açan kod yazma.** Her şey Hierarchy'de gerçek GameObject ve Project'te gerçek asset olsun. Editör araçları yalnızca menü komutları (`Fener/...`) ve batchmode'dan çağrılan statik metotlar.
- Sahne kurucu (builder) sadece menüden/batchmode'dan elle çalışır, otomatik çalışmaz (kullanıcının değişikliklerini ezmesin).
- Inspector'da ayarlanabilir alanlar `[SerializeField]` + `[Tooltip("Türkçe açıklama")]` ile açılır, böylece kullanıcı değiştirebilir.
- Her script'in başına 1–3 satır Türkçe açıklama yorumu.
- Namespace: `Fener.Core`, `Fener.Network`, `Fener.Player`, `Fener.Voice`, `Fener.Items`, `Fener.Gameplay`, `Fener.AI`, `Fener.UI`, `Fener.Audio`, `Fener.Visual`, `Fener.EditorTools`.

## 10. Ortak sözleşmeler (agent'lar arası)

```csharp
namespace Fener.Core {
  // Etkileşim: PlayerInteractor raycast ile bunu arar (collider'ın parent'ında da arar)
  public interface IInteractable {
      string GetPrompt(Fener.Player.PlayerController viewer);   // "" ise ipucu gösterme
      bool CanInteract(Fener.Player.PlayerController viewer);
      float HoldDuration { get; }                               // 0 = anında
      void OnInteractServer(ulong clientId);                    // SUNUCUDA çağrılır (PlayerInteractor ServerRpc üzerinden)
  }
  public enum GamePhase { Hub, Night, Results, GameOver }
}
```
- `Fener.Audio.AudioManager.Play(string id, Vector3 pos, float vol=1, float pitch=1)` (yerel), `AudioManager.PlayUI(string id)`, `AudioManager.PlayNet(string id, Vector3 pos)` (sunucudan çağrılırsa herkeste çalar). Ses id'leri `SfxLibrary`'de; bilinmeyen id sessizce atlanır (oyun çökmez).
- `Fener.Visual.ArtLibrary` (ScriptableObject, `Assets/Game/Settings/ArtLibrary.asset`): isimle mesh/material erişimi (`GetMesh("Lighthouse_Body")`). Prefab'lar zaten doğru mesh'leri referanslar, runtime'da nadiren gerekir.
- Oyuncu katmanları (Layers, builder kurar): 6 Player, 7 Item, 8 Enemy, 9 Ghost, 10 Interactable, 11 Water, 12 Environment.
- `Fener.Gameplay.NightManager.Instance` — singleton; diğer sistemler `OnPhaseChanged` event'ine abone olur.

## 0. KAPSAM KİLİDİ (publisher, 2026-11-20)
- Hedef: ~3$ friendslop co-op. **v1.0 = sadece Martı Adası.** Önce Demo, sonra Tam Sürüm (v1.0) yayına hazır.
- Faz 2 (Takımada Seferi, yeni adalar) v1.0 kapsamından **kesin olarak çıkarıldı** → çıkış sonrası "Büyük İçerik Güncellemesi".
- "İtibar" (reputation) mekaniği oyunda YOK.
- SON KARAR (2026-11-20 gece, stüdyo + publisher): **v1.0 = TEK ADA (Martı Adası).** Fok Kayalığı çıkış sonrası ÜCRETSİZ güncelleme. Aşağıdaki "v1.0 + 2. ada" notu geçersiz.
- (eski) GÜNCELLEME (publisher, 2026-11-20 akşam): **DEMO = Martı Adası, ilk 3 gece** (sonunda "Demo bitti — tam sürümde sezonun devamı ve yeni ada" kartı + Steam istek listesi çağrısı). **v1.0 = Martı Adası tam sezon (5 gece + sonsuz mod) + sezonu bitirince açılan 2. ada (Fok Kayalığı, §12'den).** Kalan adalar çıkış sonrası güncelleme.

## 12. FAZ 2 — ÇIKIŞ SONRASI "BÜYÜK İÇERİK GÜNCELLEMESİ" (v1.0 kapsamı DIŞI) — "Takımada Seferi"

> Kullanıcı (publisher) isteği: gündüz olunca ekip başka adaya gitsin, orada da bir şeyler yapılsın. Stüdyo başkanı tasarımı aşağıda. **Ekip hiçbir zaman bölünmez** (publisher kuralı).

### Fikir
Fener İdaresi sizi tek bir fenere değil, **Kuzey Ege Takımadası**'na atadı. Her şafakta (vardiya raporundan sonra) ekip birlikte idarenin eski motorlu teknesi **"Martı Hanım"**a biner ve sıradaki adaya geçer. Sezon = ada zinciri. Her adanın kendi feneri, kendi tehlikesi, kendi gündüz işi vardır.

### Döngü
```
GECE (ada X, fener nöbeti)  →  ŞAFAK raporu  →  TEKNE YOLCULUĞU (1–2 dk, oynanabilir)  →  GÜNDÜZ (ada Y, 4–5 dk)  →  GECE (ada Y)  → ...
```
- **Tekne yolculuğu** (kısa, komik, kimse sıkılmaz): herkes güvertede; dümen, kömür kazanı (kürekle kömür at → hız), dalgada devrilen kasalar, denize düşen arkadaşı can simidiyle çekme, martı sürüsü. Yolculukta dükkân/kozmetik açılır (eski hub işlevi teknenin kamarasına taşınır).
- **Gündüz evresi** (aydınlık, tehlike az, hazırlık): yeni adada geceye hazırlan — sönmüş feneri **yeniden çalıştır** (parçaları bul & tak), yakıt deposunu aç, eski bekçinin notlarını bul (hikâye), tuzak/fener direği kur (gece hortlaklara karşı sabit ışık), ada sakinlerinden **telgraf görevleri** al. Gündüz ne kadar iyi hazırlanırsan gece o kadar rahat → hazırlık = derinlik.
- Gündüz bitince (süre veya "Nöbete Hazırız" çanı) güneş batar, gece başlar.

### Adalar (her biri yeni harita + 1 yeni mekanik + 1 yeni tehdit)
1. **Martı Adası** (mevcut ada, öğretici): temel döngü.
2. **Fok Kayalığı**: dar kayalık, gelgit — belli saatlerde yollar sular altında kalır (gelgit saatini HUD'da gör). Tehdit: fok sürüleri yolu tıkar, iterler.
3. **Batık Kilise Adası**: yarısı batmış köy, kilise çan kulesi = fener. Mekanik: çan çalmak hortlakları uzaklaştırır ama yakıt yerine "ip" eskir. Tehdit: kilise hortlağı — sese gelir, sessiz olunmalı (sesli sohbet mikrofon seviyesi onu çeker! friendslop altını).
4. **Kömür Adası** (eski maden): fener kömürle yanar, madenden vagonla kömür taşınır (raylı fizikli vagon, 2+ kişi iter). Tehdit: maden karanlığında hortlaklar + çöken tavan.
5. **Buzul Feneri** (sezon finali): kar fırtınası, donma (kulübe/ateş yanında ısın), buz üstünde kayma. Tehdit: Sis Anası (büyük hortlak) — ekip olarak ışık + çan + fişek kombinasyonuyla kovulur. Sezon sonu sinematik + mektup.

### Neden bu çalışır (araştırma → karar)
- "İçerik çabuk bitiyor" şikâyetine cevap: 5 farklı ada, her biri kendi kuralıyla.
- Ekip birlikte seyahat eder ve birlikte keşfeder → bölünme yok.
- Gündüz = kısa, net hedefli hazırlık (odak süresi düşük oyuncuya uygun: "3 parçayı bul, feneri çalıştır").
- Tekne yolculuğu = komik ara (fizik kaosu), yükleme ekranı yerine oynanır.
- Kozmetik ödüller adaya özel (Buzul şapkası, madenci kaskı).

### Teknik not (agent'lar için)
- Her ada ayrı sahne (`Island_02_FokKayaligi.unity` ...) + `IslandDefinition` ScriptableObject (anchor'lar, tehdit listesi, gündüz görevleri, palet). `IslandLayout.Populate` ada tanımından üretir.
- NGO sahne geçişi: Tekne sahnesi (`Ferry.unity`) adalar arasında yüklenir; oyuncular tekne üzerinde (hareketli platform → oyuncu parenting/relative movement gerekir).
- `NightManager` faz listesine `Day`, `Voyage` eklenir; mevcut `Hub` → teknenin kamarası.
- Öncelik: (1) gündüz evresi mevcut adada, (2) tekne yolculuğu, (3) Fok Kayalığı, sonra diğer adalar.

## 11. Başarı ölçütü ("bitti" demek için)

- Exe build alınır, iki kopya açılır: biri Host, diğeri IP 127.0.0.1 ile katılır, ikisi de adada birbirini görür, şapka/renk görünür.
- Bir gece baştan sona oynanabilir: yakıt taşı, fener yanık kalsın, eşya teslim et, hortlaktan kaç, öl → hayalet → diril, şafak → sonuç → dükkân → sonraki gece.
- Görseller greybox değil: ekran görüntüleri stilize, renkli, ışıklı.
- Konsolda hata (Exception) yok.
- Kullanıcı Unity'yi açtığında `Assets/Game/Scenes/MainMenu.unity` açılır, Hierarchy düzenli (gruplar: `--- ENVIRONMENT ---`, `--- GAMEPLAY ---`, `--- SPAWN POINTS ---`, `--- LIGHTING ---`, `--- UI ---`), Play'e basınca çalışır.
