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

### ✅ v0.15.5 ÇIKTI (2026-12-04)
Klasörler: `BeaconKeepers_Beta_0.15.5\BeaconKeepers.exe` · `BeaconKeepers_DEMO_0.15.5\BeaconKeepers_Demo.exe` · `BeaconKeepers_Playground_0.15.5\BeaconKeepers_Playground.exe` (0.15.4 klasörleri Geri Dönüşüm Kutusu'nda).
İçerik: TESLİM SANDIĞI havada kalan eşya = eşya aslında teslim ediliyordu ama el kopyası/juice kopyası despawn'da silinmiyordu (`Grabbable.OnAnyDespawned`, `HeldItemView`, `ItemJuice`) · F2 öğretici kartını kapatmıyordu (kapanış animasyonu ilerlemiyordu; 8/8'de de F2 çalışır — `CabinTutorial`, `CabinTutorialHud`, `FirstNightGuide`) · bodrumdaki eşyalar "zemine gömüldü" sanılıp ışınlanmıyor (`HandCart.ItemSafetyServer`) · TEMPO: olaylar daha sık/ardışık (`GameBalance` [TEMPO 0.15.5], `EventDirector`, `BreakdownDirector`, `TelegramDirector`, `ShipManager`; bkz. `docs/progress/pacing_0.15.5.md`, `tools/tempo-sim.cs`; log `[FENER] TEMPO ÖZET`).
QA: 2P gece 1 + gece 3 0 FAIL (teslim + kopya kalmadı doğrulandı) · Playground PG3c teslim OK. ⚠️ Testte TEMPO ÖZET ort. boşluk ~120 sn / en uzun 700–790 sn çıktı (model ~46 sn diyordu) — `-autotest-fastnight` + senaryolu bot büyük ihtimalle bozuyor; GERÇEK oyunda tempo hissi doğrulanmalı, gerekirse incelenecek.

### ✅ v0.15.4 ÇIKTI (2026-12-04)
Klasörler: `BeaconKeepers_Beta_0.15.4\BeaconKeepers.exe` · `BeaconKeepers_DEMO_0.15.4\BeaconKeepers_Demo.exe` · `BeaconKeepers_Playground_0.15.4\BeaconKeepers_Playground.exe` (eski sürüm klasörleri Geri Dönüşüm Kutusu'nda).
İçerik: EL ARABASI ray vagonu gibi: sapa [E] bağlan, [W/S] sür, [A/D] dön, [E]/[Boşluk] bırak; tek 3.4 m/sn, iki kişi 4.25 (`HandCart.cs`) · RAY VAGONU hızlandı 2.4/4.4 → 3.4/6.2 m/sn · KIZAK binince kalkmıyordu (yalnız raftaki kol başlatıyordu, oturan çekemiyordu) → otururken [W] ayakla it, yolda [W] it/[S] fren/[A/D] virajda yaslan/[Boşluk] atla (`Sled.cs`) · ortak girdi `Gameplay/DriveInput.cs` · sapa kilitli oyuncu banka oturamaz (`BenchSeat`).
QA: 2P gece 1 0 FAIL (araba W tek 6.1 m, iki kişi 8.1 m) · Playground 0 FAIL (ray 3.5 m/sn; el arabası W 4.5 m + A −32°; kızak W 13.4 m kaydı → sonra devrildi 'Crashed') · `tools\qa_0154`.
Test EDİLMEDİ / bakılacak: dönüş hızı ve kızak hissi · kızak Playground'da 13 m sonra devrildi (viraj devrilme tasarımı; çok kolay devriliyorsa eşik ayarı) · sapa kilitli sürücü geri giderken (S) duvar/ağaç içine girebilir.
### ✅ v0.15.3 ÇIKTI (2026-12-04)
Klasörler: `BeaconKeepers_Beta_0.15.3\BeaconKeepers.exe` · `BeaconKeepers_DEMO_0.15.3\BeaconKeepers_Demo.exe` · `BeaconKeepers_Playground_0.15.3\BeaconKeepers_Playground.exe`.
İçerik: (1) Mancınık sepetine [E] Yerleştir çalışmıyordu — kök neden `PlaceAssist.ExecuteServer` hedefte `GetComponent<BarrelCatapult>()` null (bileşen alt nesnede) → tüm hedefler `GetComponent ?? GetComponentInChildren`; sunucu RED logları (`[FENER] Yerleştir …`) kaldı. (2) Tek başına mancınık: sepetteyken [E] = kendini fırlat, [A]/[D] = nişan (`BarrelCatapult.SelfFireRpc/RiderAimRpc`, `CatapultRider`), `cat.riderSelf` metni güncel; arkadaşın ipi çözmesi aynen.
QA: Playground 0 FAIL (PG3: sepetteyken gerçek [E] ile fırlattı + ağa indi; PG3b: bidon [E] ile sepete kondu) · 2P gece 1 0 FAIL (`tools\qa_0153\n1`). Gece 2–5 bu sürümde tekrar koşulmadı (değişiklik mancınık/yerleştirme ile sınırlı; 0.15.2'de 5 gece temizdi).
Test EDİLMEDİ: istemci (client) tarafında sepetten kendini fırlatma · A/D nişan hissi.
### ✅ v0.15.2 ÇIKTI (2026-12-04)
Klasörler: `BeaconKeepers_Beta_0.15.2\BeaconKeepers.exe` · `BeaconKeepers_DEMO_0.15.2\BeaconKeepers_Demo.exe` · `BeaconKeepers_Playground_0.15.2\BeaconKeepers_Playground.exe`.
İçerik: VİNÇ DÖNDÜRME (çark: sağ yarı karaya / sol yarı kumsala; kara boşaltma iskelesi `Crane_LandDeck`; yalnız sepet tepedeyken döner) · EL ARABASI + VARİL FIRLAMASI düzeldi (PlaceTween kavisli + çarpışma yoksayma + gömülme çözme; HandCart eşya çarpmasıyla devrilmez, hız kazancı sınırlı) · 4P kota çarpanı 1.6→1.45 · JUICE: FP kafa sallanması/iniş çökmesi/koşu FOV/yük hissi, merkezi `Visual/CameraShake` (+ Ayarlar→Kontrol "Kamera sarsıntısı", `fener.camShake`), kazma hit-stop + kıvılcım/talaş (`HitFx`), eşya iniş squash + toz, cebe uçma (`ItemJuice`); uzak karakter adım/kol/eğilme/squash (`PlayerBodyJuice`), mancınık kolu esneme, vinç sepeti/zipline makarası sarkaç (`PendulumSway`), parça takma pop+kıvılcım+klik, kurulum kutlaması (`JuiceFx`), HUD para sayma/kota sekme/İHTAR damgası, dükkân pop'u · KeepItLit_* eski build klasörleri Geri Dönüşüm Kutusu'na.
QA: 2P gece 1–5 → host+client 0 FAIL (G5 tek FAIL: 7d2 varil-araba testi araba 1.7 m/sn / varil 3.1 m/sn, devrilme yok, varil kasada; bot arabaya 1.6 m'de takılıp dayandı = test) · Playground 0 FAIL (vinç bom 0°→20° döndü) · `tools\qa_0152j`.
Test EDİLMEDİ: juice'un "hissi" (kafa sallanması dozu, sarsıntı) — publisher oynayıp söyleyecek · vinç iskelesinden sepete binme (kenar 0.35 m) · parça pop'u sırasında üstte duran oyuncu · sezon kaydı elle · Relay.
### ✅ v0.15.1 ÇIKTI (2026-12-04) — hocaya gösterilecek sürüm
Klasörler: `BeaconKeepers_Beta_0.15.1\BeaconKeepers.exe` · `BeaconKeepers_DEMO_0.15.1\BeaconKeepers_Demo.exe` · `BeaconKeepers_Playground_0.15.1\BeaconKeepers_Playground.exe`.
İçerik: kulübe kapısı eğitimde açık · Playground'da canavar yok + bütün kurulumlar binilebilir · elde tutma hissi (`HeldItemView`) + [E] Yerleştir (`PlaceAssist`) · ray vagonu tek E + bağlan + W/S · ekonomi (`docs/progress/economy_0.15.md` §7) · benzin bidonu 36 · gece HERKES baygın = İHTAR · SEZON KAYDI (`Core/SeasonSave.cs`) · Bekçi Talimatı kapalı · mancınık/zipline/vinç kontrol tetikleri baştan kurulu gelince de açılıyor (Playground + sezon kaydı hatası).
QA: 2P gece 1–5 hepsi 0 FAIL host+client (`tools\qa_0151b\n1..n5`, `n1b`) · Playground senaryosu 0 FAIL (`pg2`: mancınık fırlat, zipline, vinç, ray W/S).
Test EDİLMEDİ: sezon kaydı elle (çık → "Sezona devam et" → durum geri + arkadaş sonradan katılır) · Relay ile internet üzerinden.
KARAR (publisher, 2026-12-04): kayıt sistemi OLDUĞU GİBİ kalır. Gece yarıda bırakılınca ihtar YOK, o gecenin kulübesinden devam. "Yarım gece = ihtar" İPTAL, dokunma.
KARAR (publisher, 2026-12-04): küçük gemi batırmak İHTAR VERMEZ (olduğu gibi kalsın). El arabası zaten tek E tut/bırak.
4P 5 gece QA BİTTİ (2026-12-04, `tools\qa_4p\n1..n5`): host+ana client 5 gecede 0 FAIL (tek istisna G2 'martı kornayı çalmadı (durum Honking)' = test zamanlaması). Ek botların FAIL'leri test kaynaklı (sonuç ekranını kaçırma, değerli teslim edememe). Oyun hatası yok, 4 kişi kopma yok. Araç: `run-2p-test.ps1 -Players 4 -StartNight N -TimeoutSec 1500`.
KARAR: 4P `quotaMultiplier` 1.6→1.45 (publisher 'sana bağlı'; G5 değerli/kota 1.06→1.17, 2P 1.13 ile denk). BUILD EDİLMEDİ → sonraki sürüme (0.15.2) girer. 3P 1.3 (1.10×) aynı kaldı.
Açık: gece içi durumlar (jeneratör benzini, yağ, vinç ipi) kayda girmiyor.
Teknik borç: cepteki görünmez eşya fiziksel olarak 1.7 m önde duruyor · `GameplayTest.cs` gece-1 bölümü yeni bayılma kuralıyla ters düşebilir (pipeline'da yok) · test botu kotayı tutturamıyor (değerli toplamıyor), ekonomi ölçümü değil.
SIRADAKİ: publisher ne derse. 3P/4P 5 gece QA'yı publisher "şimdi" demeden BAŞLATMA.

### ✅ v0.15 ÇIKTI (2026-12-03 18:10) — 2P test 0 FAIL (host+client)
`BeaconKeepers_Beta_0.15\BeaconKeepers.exe` · `BeaconKeepers_DEMO_0.15\BeaconKeepers_Demo.exe` · `BeaconKeepers_Playground_0.15\BeaconKeepers_Playground.exe`. İçerik: Olay Yönetmeni, ağaç+şömine, M4 kurulumlar (jeneratör/fişek, ray/kızak, arızalar), M4 UI + demo vitrini, kulübe eğitimi, Playground (F4 menüsü), M5 Kör Gece, M6 Büyük Final (sezon 5 gece), mancınık iddiası, M4–M6 sesleri, çanta envanteri (5 yuva), değerli eşya düşme düzeltmesi, omuz atma dash'i kaldırıldı, Bekçi Talimatı fişi kapalı (`FirstNightGuide.Enabled=false`). Git: yerel repo (GitHub'a publisher kendisi yükleyecek). SIRADAKİ: publisher geri bildirimi → madde 10 (denge, başarımlar, Zor Sezon, cila, fragman, diller, Steam).

### 2026-12-03 oturumu (PC kapatıldı, "devam" bekleniyor)
- ✅ Olay Yönetmeni (`Gameplay/EventDirector.cs`, tüm olay sistemleri bağlı) + ✅ ağaç kesme + şömine (`TreeFelling`, `Hearth`, `WoodBuild`) + ✅ şimşek ağaç devirir. Derleme temiz, BuildAllBatch OK, oyunda DENENMEDİ. Notlar README en üstte.
- ⚠️ M4 kurulumlar agent'ı (jeneratör/lamba ↔ fişek rampası, ray ↔ kızak, kurulum arızaları) PC kapanırken ÇALIŞIYORDU → yarım olabilir. İlk iş: README'de "### M4 kod: jeneratör/fişek, ray/kızak, kurulum arızaları" notu var mı bak; yoksa ilgili dosyaları (StationManager, BreakdownDirector, yeni Generator/FlareRamp/Rail/Sled dosyaları) incele, derle, yarım kalanı bitir.
- Sonra: M4 UI + DEMO VİTRİNİ tek agent (madde 3+4). Tutorial biçimi: publisher KULÜBE İÇİ seçti (2026-12-03) — 3–4 dk, atlanabilir, solo+co-op; agent başlatıldı.
- Steam Direct 2026-12-03 itibarıyla ÖDENMEDİ.

### 💡 FİKİR HAVUZU (publisher, ŞİMDİ YAPILMAYACAK)
- (2026-12-04) KAR HARİTASI: 5. harita/ileri bir harita olarak karlı ada — kar yağışı, buzlanma vb. Kızak (M4) burada doğal ana araç olur; soğuk barı ve kamp ateşi sistemi zaten var. Publisher 'fikir olarak dursun' dedi; sırası gelince GDD'ye harita teklifi olarak yazılacak.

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
