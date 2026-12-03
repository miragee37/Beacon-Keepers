# YENİ OTURUM — Beacon Keepers (2026-12-02)

Yeni sohbette ilk iş bunu oku, sonra `docs/HANDOFF.md` (en üst bölüm) ve gerekirse `docs/progress/README.md`. Uzun belgeleri baştan sona okuma; sadece ilgili bölümü oku (token tasarrufu).

## 1. Kimler, nasıl çalışıyoruz
- Kullanıcı = **publisher** (Türkçe, samimi: "abi/aga"). Sen = **stüdyo başkanı**: planla, alt agent'lara (Agent tool, Opus, arka planda) dağıt, sonuçları ekran görüntüsünden kontrol et, dürüst raporla.
- Oyun: **Beacon Keepers** (TR alt ad "Fener Bekçileri"), 1–4 kişilik online co-op friendslop, Unity 6.3 URP + Netcode for GameObjects + Relay. Proje `oyundeneme/`, kod `oyundeneme/Assets/Game/Scripts/`, namespace `Fener.*`. 3. parti varlık yok, her şey kodla üretilir.
- Bağlayıcı belgeler: `docs/GDD.md` (özellikle §3 "ÇEKİRDEK DÖNGÜ v3" madde 1–9), `docs/ART_BIBLE.md`.

## 2. ÇALIŞMA KURALLARI (publisher kararları — uy)
1. **TOKEN AZ HARCA.** Kısa brief, kısa rapor, gereksiz okuma/render yok. Basit işleri (tek dosya, birkaç satır) agent'sız kendin yap.
2. **Aynı anda en fazla 2 agent**, farklı alanlarda (ör. kod + sanat). Her agent **tek iş / tek uzmanlık**.
3. **Agent'lar build ALMAZ, 2P test KOŞMAZ** — sadece derleme (+ prefab/sahne değiştiyse `GameBuilder.BuildAllBatch` doğrulaması). QA'yı aşama sonunda **stüdyo başkanı tek seferde** yapar (1 build + 1 `tools/run-2p-test.ps1` + toplu düzeltme).
4. **Sormadan sırayla ilerle** (otopilot); her aşama bitince kısa haber ver.
5. **Build teslimi (publisher 2026-12-03): HER SÜRÜMDE 3 BUILD** — `BeaconKeepers_Beta_0.X\BeaconKeepers.exe` + `BeaconKeepers_DEMO_0.X\BeaconKeepers_Demo.exe` + `BeaconKeepers_Playground_0.X\BeaconKeepers_Playground.exe`. Her teslimde tam klasör adı + exe + değişiklik listesi + test edilmeyenler yaz.
6. **HIZLANMAMIZ LAZIM** (publisher): paralel 2 agent'ı boş bırakma, bir biter bitmez sıradakini başlat; QA'yı aşama sonuna sakla.
7. Unity editörü agent'lar çalışırken KAPALI. Derleme/metot: `powershell -ExecutionPolicy Bypass -File tools/unity-run.ps1 -Method <Ns.Class.Method> [-Graphics]`. Testler `-mute` ile sessiz koşar.
8. Lisans takılırsa (`Unity.Licensing.Client.exe` asılı kalır, CS0234 Netcode hataları): kullanıcıdan işlemi kapatmasını / yeniden başlatmasını iste, kendin öldürmeye çalışma.

## 3. DURUM (2026-12-02)
- Son teslim: `BeaconKeepers_Beta_0.14.1` + `BeaconKeepers_DEMO_0.14.1` (2P test 0 FAIL).
- Bitti: M1 gemi yayı (gece 20/20/25 dk), M2 (kamp ateşi, parça parça satın alma, boru hattı, varil mancınığı + oyuncu fırlatma, şiş), M3 (sis gecesi, el/oto/martı düdüğü, bodrum, kazma/balta, kaya düşmesi, yağlayıcı, kule vinci, zipline + sapan, dükkân "Kurulumlar" sayfası, kompakt istasyon etiketi), kapılar + kulübe kilidi, ifade çarkı + ifade kamerası, solo iki kişilik taşıma, fırtına + soğuk barı, M4 modelleri.
- Kodlandı ama build edilmedi: martılar elden eşya kapmıyor (`Seagull.StealFromPlayers=false`).
- **YARIM (kota kesti):** `EventDirector` (Olay Yönetmeni) ve ağaç kesme + şömine agent'ları. Kod derleniyor ama iş yarım olabilir → önce `docs/progress/README.md` notlarına ve ilgili dosyalara bak, yarım taşınmış sistem bırakma.

### ⏸ v0.15.1 YARIM (2026-12-04 gece, publisher PC kapattı) — "devam" deyince BURADAN
Kodda bitti, derleniyor: kulübe kapısı eğitimde açık · Playground'da canavar yok + kurulumlar kullanılabilir (cep eşyası binerken çantaya, F4 ışınlama noktaları) · elde tutma hissi (`HeldItemView`) + [E] Yerleştir (`PlaceAssist`) · ray vagonu tek E + bağlan + W/S · ekonomi (`docs/progress/economy_0.15.md` §7) · benzin bidonu 36 · gece HERKES baygın = İHTAR (kulübede değilse) · SEZON KAYDI (`Core/SeasonSave.cs`: şafakta + gece başında kaydeder; para/ihtar/yükseltmeler/kurulumlar/ağaçlar; menüde "Sezona devam et") · Bekçi Talimatı kapalı.
Son QA turu (BuildEverything OK): gece 1 ve 2 → 0 FAIL host+client (`tools\qa_0151b\n1,n2`). Gece 3'te publisher durdurdu.
SIRA: (1) **YENİ İŞ (publisher onayladı):** gecenin ortasında çıkıp "devam et" = o gece için İHTAR. Öneri: gece başı kaydına `nightInProgress=true` yaz, şafak kaydı false yapar; yüklerken true ise strikes+1 (3'e ulaşırsa "Kovuldunuz" → yeni sezon). Menüde "Devam et" satırında uyar: "Yarım bırakılan vardiya: +1 İHTAR". Yükseltme/para/kurulumlar KORUNUR (publisher: "ilk 3te yapılan yükselmeler kalsın"). → (2) BuildEverythingBatch → (3) gece 3,4,5 QA (`-StartNight N`, çıktı `tools\qa_0151b\nN`) + kaydı elle dene (çık → devam et) → (4) BuildPlaygroundBatch (GameBuilder `PlaygroundExePath` hâlâ `_0.15` → 0.15.1'e çevir) + `-Scenario playground` testi → (5) BuildDemoBatch → (6) Beta/DEMO/Playground 0.15.1 klasörleri + commit.
Açık (karar bekliyor): küçük gemi batırmak ihtar mı? · gece içi durumlar (jeneratör benzini, yağ, vinç ipi) kayda girmiyor — gece baştan başladığı için sorun sayılmadı.

### ✅ v0.15 ÇIKTI (2026-12-03 18:10) — 2P test 0 FAIL (host+client)
`BeaconKeepers_Beta_0.15\BeaconKeepers.exe` · `BeaconKeepers_DEMO_0.15\BeaconKeepers_Demo.exe` · `BeaconKeepers_Playground_0.15\BeaconKeepers_Playground.exe`. İçerik: Olay Yönetmeni, ağaç+şömine, M4 kurulumlar (jeneratör/fişek, ray/kızak, arızalar), M4 UI + demo vitrini, kulübe eğitimi, Playground (F4 menüsü), M5 Kör Gece, M6 Büyük Final (sezon 5 gece), mancınık iddiası, M4–M6 sesleri, çanta envanteri (5 yuva), değerli eşya düşme düzeltmesi, omuz atma dash'i kaldırıldı, Bekçi Talimatı fişi kapalı (`FirstNightGuide.Enabled=false`). Git: yerel repo (GitHub'a publisher kendisi yükleyecek). SIRADAKİ: publisher geri bildirimi → madde 10 (denge, başarımlar, Zor Sezon, cila, fragman, diller, Steam).

### 2026-12-03 oturumu (PC kapatıldı, "devam" bekleniyor)
- ✅ Olay Yönetmeni (`Gameplay/EventDirector.cs`, tüm olay sistemleri bağlı) + ✅ ağaç kesme + şömine (`TreeFelling`, `Hearth`, `WoodBuild`) + ✅ şimşek ağaç devirir. Derleme temiz, BuildAllBatch OK, oyunda DENENMEDİ. Notlar README en üstte.
- ⚠️ M4 kurulumlar agent'ı (jeneratör/lamba ↔ fişek rampası, ray ↔ kızak, kurulum arızaları) PC kapanırken ÇALIŞIYORDU → yarım olabilir. İlk iş: README'de "### M4 kod: jeneratör/fişek, ray/kızak, kurulum arızaları" notu var mı bak; yoksa ilgili dosyaları (StationManager, BreakdownDirector, yeni Generator/FlareRamp/Rail/Sled dosyaları) incele, derle, yarım kalanı bitir.
- Sonra: M4 UI + DEMO VİTRİNİ tek agent (madde 3+4). Tutorial biçimi: publisher KULÜBE İÇİ seçti (2026-12-03) — 3–4 dk, atlanabilir, solo+co-op; agent başlatıldı.
- Steam Direct 2026-12-03 itibarıyla ÖDENMEDİ.

### BEKLEYEN PUBLISHER İSTEĞİ (2026-12-03) — publisher "şimdi yap" diyene kadar BAŞLAMA
- **3 kişilik ve 4 kişilik, toplam 5 gecelik QA** (her gece + ekonomi o oyuncu sayılarında nasıl). Gerekirse run-2p-test'i 3–4 örneğe genişlet. Referans: `docs/progress/economy_0.15.md`.

## 4. YAPILACAKLAR (sırayla)
1. **Olay Yönetmeni'ni bitir** (GDD v3 madde 8: aynı anda 1 büyük + 1 küçük talep, 45–90 sn sakin pencere, final öncesi 2 dk arıza yok, kuyruk) + **ağaç kesme + şömine**'yi bitir.
2. **M4 kalan kod:** jeneratör + lambalar ↔ fişek rampası; ray ↔ yokuş kızağı; kurulum arızaları (madde 7: boru kopar, halat yıpranır, jeneratör tıkanır — uyarılı, Olay Yönetmeni'nden).
3. **M4 UI:** dükkân `ShopScreen.PairRows`'a yeni çiftler, `ColdGauge`'u UIBuilder'a taşı.
4. **DEMO VİTRİNİ:** demoda boru hattı + mancınık açık; diğer kurulumlar dünyada "Tam sürümde" tabelası, dükkânda kırmızı "TAM SÜRÜMDE" damgası; Demo Sonu mektubu metni.
5. **YENİ — PLAYGROUND BUILD (publisher):** ayrı bir "Playground" sahnesi + ayrı exe (`BeaconKeepers_Playground_0.X`): bütün mekanikler hazır kurulu ve yan yana (mancınık + oyuncu fırlatma, vinç, zipline + sapan, düdükler, yağlayıcı, boru hattı akışı, kazma/kaya, balta/ağaç, şiş/kamp ateşi, fırtına/sis/soğuk aç-kapa düğmeleri, ifade çarkı, kapılar). Gece/kota/ihtar yok, sınırsız akçe, parça sandıkları elde. Amaç: hızlı deneme + geri bildirim. `GameBuilder`'a `BuildPlaygroundBatch` ekle.
6. **YENİ — TUTORIAL (arkadaş geri bildirimi):** oyun nasıl oynanır açık değil. Mevcut 9 adımlı "ilk gece rehberi"nin ötesinde kısa, oynanabilir bir öğretici: kulübede (gece öncesi) kontroller + taşıma/fırlatma + yakıt + tamir + kurulum + mancınık; atlanabilir; solo ve co-op'ta çalışsın. Playground ile ortak parçalar kullanılabilir. (Hangi biçim — ayrı tutorial adası mı, kulübe içi eğitim mi — publisher'a kısaca sor veya öner.)
7. **QA → `BeaconKeepers_Beta_0.15` + `BeaconKeepers_DEMO_0.15` (+ Playground).**
8. **M5:** 4. gece "Ay Tutulması / Kör Gece" (GDD "5 GECE ÖNERİSİ"). **M6:** 5. gece "Büyük Final". Sezon 5 gece (~115 dk).
9. Kumar: mancınık atışlarına iddia ("100 akçesine Ahmet ağa düşer!"), sadece oyun içi akçe.
10. Yayın öncesi: denge, başarımlar ("Mancınıkla uç" vb.) + kozmetikler, Zor Sezon, C kalanı (keşif evleri, salıncak, yemişler), cila, fragman modu + fragman, diller (DE/ES/IT/PT), Steam sayfası, `Demo.StoreUrl`.

## 5. Takvim / publisher'dan beklenen
- **Next Fest İPTAL (publisher 2026-12-03)** — Next Fest acelesi yok, sabit tarih yok. Demo/tam sürüm zamanı publisher'la belirlenecek; fiyat ~3 $.
- Publisher **Steam Direct (100 $)** ödemesini yapmalı (30 gün bekleme). 2026-12-03 itibarıyla HENÜZ ÖDENMEDİ (hatırlatıldı) → yapıldıysa tarihi sor.
- Haftalık kota ~5 adet 5 saatlik hak; tahmin: bir hakta M4 kalanı + demo, sonra M5, M6.
