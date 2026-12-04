# Ekonomi analizi — 5 gecelik sezon (v0.15, 2026-12-03)

Yalnız okuma + hesap; kod değiştirilmedi. Kaynaklar: `Core/GameBalance.cs` + `Settings/GameBalance.asset`, `NightManager`, `SpawnDirector`, `GameplayPrefabs.asset` (eşya ağırlıkları), `PrefabFactory` (eşya değerleri), `TelegramDirector`, `SosDirector`, `ShipManager`/`Ship`, `StationTypes.cs` (StationCatalog), `GameplayTypes.cs` (UpgradeCatalog) + `CabinSystems.prefab` (Shop fiyatları), `BarrelCatapultBets.cs`, `Demo.cs`, GDD §3 v3. Playground hariç.

> **Asset uyarısı:** `GameBalance.asset` eski; `nightDurations`, `quotaDurationReference`, `spawnDurationReference`, `mail*`, `flagship*`, `telegram*`, `bash*`, solo sürükleme alanları ASSET'te YOK → kod varsayılanı kullanılır. `baseQuota`, `quotaMultiplier`, `valuableCount`, `ship*`, `wreckItems*` ise asset'te VAR → bunları değiştirirken **asset'i de** değiştirmek gerekir (kod varsayılanı tek başına etkisiz).

## 1. Formüller (koddan)
- **Kota** = `baseQuota 460 × (1 + 0.4·gece) × quotaMultiplier{0.6,1,1.35,1.7} × süre/1200` (Gece 3–5 = 1500 sn → ×1.25). Değiştirici: Ay Işığı ×0.85, Martı ×0.8, Bol Yakıt ×1.2.
- **Değerli eşya** sayısı = `valuableCount{10,14,18,22} × süre/600` (20 dk ×2, 25 dk ×2.5); %60 gece başı, %40 gecenin %42'sinde. Ortalama değer (ağırlıklı, gece arttıkça pahalılar sıklaşır): G1 63 · G2 75 · G3 80 · G4 84 · G5 87 akçe. Enkaz listesi ort. ≈113.
- **Telgraf**: `rand(2..4) (+1 3P+) × lerp(1, süre/600, 0.5)` (20 dk ×1.5, 25 dk ×1.75), her tür gecede 1 kez (6 tür + martı). Ort. ödül 95 × (1 + 0.2·(oyuncu−1)). Enkaz sandığı +2–3 enkaz eşyası, kuyu +1 eşya.
- **Gemiler**: küçük 2–4 × 50 (selam); posta 200 (G1,G2,G4: 1 · G3: 2 · G5: 2 + amiral 500 = 900). ThickFog ×1.5 (teslim + gemi).
- **SOS** (yalnız G4, 2 çağrı): çağrı başı eşya {4,5,7,8} (enkaz başı 1 külçe sandığı 200 + hafifler ≈78) + eşya başı 30 + tam set 120 (× 1+0.2·(oyuncu−1)).
- **Kasa**: başarılı gece kazancın %100'ü kasaya (kota sadece eşik, fazlası kesilmez). Başarısız: %50.

## 2. Gece × oyuncu tablosu (MEVCUT değerler)
Tavan = tüm değerli + beklenen telgraf + 3 küçük gemi + posta + SOS + ~300 keşif ekstrası. Gerçekçi = %65 toplama (posta %100).

| Oyuncu | Gece | Kota | Eşya (adet / değer) | Tavan | Gerçekçi %65 | Gerçekçi / Kota | Kümülatif kasa (%65) |
|---|---|---|---|---|---|---|---|
| 1P | 1 | 276 | 20 / 1267 | 2328 | 1583 | **5.7×** | 1583 |
| 1P | 2 | 386 | 20 / 1498 | 2559 | 1733 | 4.5× | 3316 |
| 1P | 3 | 621 | 25 / 1991 | 3316 | 2295 | 3.7× | 5611 |
| 1P | 4 | 759 | 25 / 2093 | 4568 | 3039 | 4.0× | 8650 |
| 1P | 5 | 897 | 25 / 2184 | 4009 | 2921 | 3.3× | **11571** |
| 2P | 1 | 460 | 28 / 1773 | 2917 | 1966 | **4.3×** | 1966 |
| 2P | 2 | 644 | 28 / 2097 | 3241 | 2177 | 3.4× | 4143 |
| 2P | 3 | 1035 | 35 / 2787 | 4207 | 2875 | 2.8× | 7018 |
| 2P | 4 | 1265 | 35 / 2931 | 5887 | 3897 | 3.1× | 10915 |
| 2P | 5 | 1495 | 35 / 3057 | 4977 | 3550 | 2.4× | **14465** |
| 3P | 1 | 621 | 36 / 2280 | 3639 | 2435 | 3.9× | 2435 |
| 3P | 3 | 1397 | 45 / 3583 | 5187 | 3512 | 2.5× | 8653 |
| 3P | 5 | 2018 | 45 / 3931 | 6035 | 4238 | 2.1× | **17913** |
| 4P | 1 | 782 | 44 / 2787 | 4247 | 2831 | 3.6× | 2831 |
| 4P | 3 | 1760 | 55 / 4379 | 6091 | 4099 | 2.3× | 10091 |
| 4P | 5 | 2542 | 55 / 4804 | 7016 | 4875 | 1.9× | **20892** |

(3P/4P G2: kota 869/1095, gerçekçi 2706/3161; G4: 1708/2151, 5022/5926.) Temkinli %40 toplamada bile 2P G1 ≈1290 (2.8× kota), G5 ≈2300 (1.5×).

Gelir dağılımı (2P, G1, tavan): değerli 1773 · telgraf ~494 · küçük gemi 150 · posta 200 · keşif ~300. G4'te SOS tek başına ~1700 (2P) — gecenin en büyük kalemi.

## 3. Harcama seçenekleri
Kurulumlar (parça parça, `StationCatalog.PartPrice`; **hepsi Gece 1'den itibaren alınabilir**, gece kilidi yok; demoda yalnız boru + mancınık):

| Kurulum | Parçalar | Toplam |
|---|---|---|
| Boru hattı | 3 kısa ×50 + 2 uzun ×100 (G1'de 1 kısa bedava) | 350 (300) |
| Mancınık | çatı 120 + kol 100 + ağ 80 | 300 |
| Yağlayıcı | 60 + 60 | 120 |
| Kule vinci | 120 + 100 + 90 | 310 |
| Zipline/sapan | 80 + 70 + 50 | 200 |
| Otomatik düdük | 110 + 90 | 200 |
| Martı düdüğü | 60 + 50 | 110 |
| Jeneratör + lamba | 220 + 3×35 + 3×25 | 400 |
| Fişek rampası | 90 + 60 + 40 | 190 |
| Araba rayı | 5×50 + tampon 50 | 300 |
| Yokuş kızağı | 90 + 40 | 130 |
| **11 kurulum** | | **2610 (2560)** |

Yükseltmeler (Shop, yalnız kulübede): Büyük Depo 220 · Pil 150 · Fişek Paketi 130 · Botlar 190 · Yağlı Dişliler 170 · Bekçi Kuşu 260 = **1120**. Kozmetikler kasadan para almıyor (sink değil). **Toplam sink ≈ 3680.**

## 4. İhtar / başarısızlık
| Koşul | Sonuç |
|---|---|
| Fener 20 sn kesintisiz sönük (`lighthouseOutFailSeconds`) | Gece biter, başarısız |
| Herkes hayalet 3 sn (`allGhostsGraceSeconds`) | Gece biter, başarısız |
| Posta / amiral gemisi kayalara binerse | Şafakta başarısız (kota tutsa bile) |
| Şafakta kazanç < kota | Başarısız |
| Başarısız gece | +1 ihtar, kazancın %50'si kasaya, AYNI gece aynı kota ile tekrar |
| 3 ihtar (`maxStrikes`) | GameOver → koşu sıfır (kasa, yükseltme, kurulum, gece 1) |
İhtarlar sezon boyu birikir, başarıyla silinmez.

## 5. Bulgular
1. **Kota çok kolay (2–6×).** %65 toplamada her gece kota 2–6 kat aşılıyor; %40'ta bile G1–G2 ~2–3×. Kota yalnız feneri söndüren/posta gemisini batıran ekipte anlam taşıyor; GDD madde 7 "kota ön planda kalır" sağlanmıyor. Yeni **çanta (5 yuva × 5 yığın)** taşıma hızını katlıyor → gerçek toplama oranı %65'in de üstüne çıkabilir; kota çanta öncesine göre ayarlı.
2. **Para G2'de bitiyor, sonra anlamsız.** 2P kümülatif kasa G2 sonunda 4143 > tüm sink 3680 → 11 kurulum + 6 yükseltme G3 başında alınmış olur; sezon sonu ~14.5k (4P ~21k) boş kasa. GDD: parçalar "birkaç gecede" tamamlanmalı, Gece 5'te "tüm istasyon devrede", ikili seçim (düzgün↔absürt) tartışma doğurmalı → şu an seçim baskısı yok. Ayrıca GDD sırası (G2: düdük/yağlayıcı/vinç, G3: jeneratör/ray) kodda zorlanmıyor.
3. **Küçük gemi batırmak selamdan kârlı.** Her kaza (küçük gemi dahil) 4–8 enkaz eşyası (ort. ≈113 → ~680 akçe) doğuruyor, selam 50; küçük gemi kazası ihtar vermiyor. Ters teşvik: "feneri kısa söndür, gemi batsın, kumsalı topla".
4. **İddia = gece başı +300 para basma.** 2P'de binici "denize nişan", diğeri 100 deniz ×3 → +200/atış; tavan 300/gece sabit, oyuncu sayısından bağımsız → sezonda +1500 (bugünkü toplam sink'in %40'ı). Kasaya doğrudan gider (kotaya sayılmaz). Not: `m_BetProfitNightNo` koşu sıfırlanınca sıfırlanmıyor (küçük; yeni koşu G1 tavanı önceki koşunun G1 kârıyla paylaşılır).
5. **Solo adil mi:** oran olarak en kolay (kota ×0.6, eşya ×0.71 + telgraf/gemi/posta sabit), ama tek kişi yakıt+arıza+taşıma yapıyor ve Bekçi Kuşu bedava → kişi başı kota (276) 2P'den (230) biraz yüksek. Sorun değil; asıl sınır taşıma süresi. Solo'da iddia yok (doğru).
6. **G4 sıçraması:** SOS ~1350 (1P) – ~2900 (4P) ek → G4 geliri G5'ten büyük; G5 kotası en yüksek ama posta+amiral 900 ile yine rahat.
7. **Demo (1 gece):** 2P ~1966 kasa, alınabilir yalnız boru (300) + mancınık (300) + yükseltmeler → ilk tekrar gecesinde hepsi biter; `DemoCatapultAdvanceServer` (≤150) hiç tetiklenmez. GDD "demo: 1–2 parça, tamam hat yok, tekrar gecesinde kasayla devam" ile uyumlu ama kota tadımlık bile değil.

## 6. Öneriler (uygulanmadı — kod + asset ikisi birden)
| Dosya / alan | Şimdi → Öneri | Gerekçe |
|---|---|---|
| `GameBalance.baseQuota` (asset+kod) | 460 → **620** | Kota ön plana |
| `GameBalance.quotaGrowthPerNight` (kod; asset'te var) | 0.4 → **0.5** | Geç geceler daha gergin |
| `GameBalance.quotaMultiplier` | {0.6,1,1.35,1.7} → **{0.65,1,1.3,1.6}** | Eşya ölçeğiyle hizalı |
| `GameBalance.valuableCount` | {10,14,18,22} → **{8,12,15,18}** | Ada kalabalığı + gelir −15%; çanta telafi eder |
| `GameBalance.wreckItemsMin/Max` | 4/8 → **1/2** | Gemi batırma teşviki kalkar |
| `GameBalance.shipSaluteBonus` | 50 → **80** | Selam > kaza (kaza ~170 ama uzak kumsal) |
| `SosDirector.lootByPlayers` / `perItemBonus` / `fullSetBonus` (prefab) | {4,5,7,8}/30/120 → **{3,4,6,7}/20/80** | G4 sıçramasını yumuşat |
| `BarrelCatapultBets.BetNightProfitCap` / `BetOdds` | 300 / {2,1.5,3} → **100 / {2,1.5,2.5}** | Para basma kapanır, iddia eğlence kalır |
| `StationCatalog.PartPrice` (~×1.45) | kısa 50→75, uzun 100→140, çatı 120→170, kol 100→140, ağ 80→110, yağ 60→100 ×2, vinç 120/100/90→170/150/130, zip 80/70/50→120/100/80, düdük 110/90→170/130, martı 60/50→90/70, jeneratör 220→300, makara 35→55, lamba 25→45, rampa 90/60/40→130/90/60, ray 50→75 (×5 + tampon 75), kızak 90/40→130/60 | 11 kurulum 2610 → **3855** (GDD kit fiyatlarına yakın: yağlayıcı 200, jeneratör 600) |
| `UpgradeCatalog.DefaultPrice` + `CabinSystems.prefab` Shop.offers | 220/150/130/190/170/260 → **280/190/160/240/210/320** | 1120 → 1400 |
| (isteğe bağlı kod) `StationCatalog.UnlockNight(id)` + `PartBlockOf` kontrolü | yok → boru/mancınık G1, yağlayıcı/düdük/martı/vinç/zipline G2, jeneratör/rampa/ray/kızak G3 | GDD gece–kurtuluş sırası; erken "her şeyi al" engellenir |

**Öneriyle beklenen** (toplam sink ≈ 5255):
| Oyuncu | Kota G1→G5 | %65 gerçekçi / kota G1→G5 | %40 / kota G1→G5 | Kümülatif kasa (%65) G2 / G4 / G5 |
|---|---|---|---|---|
| 1P | 403 · 604 · 1008 · 1259 · 1511 | 3.3 → 1.7× | 2.2 → 1.3× | 2762 / 7138 / 9677 |
| 2P | 620 · 930 · 1550 · 1938 · 2325 | 2.8 → 1.4× | 1.8 → 1.0× | 3587 / 9318 / 12486 |
| 3P | 806 · 1209 · 2015 · 2519 · 3022 | 2.6 → 1.2× | 1.7 → 0.9× | 4406 / 11701 / 15442 |
| 4P | 992 · 1488 · 2480 · 3100 · 3720 | 2.4 → 1.1× | 1.6 → 0.8× | 5077 / 13450 / 17659 |

Sonuç: G1 öğretici rahat kalır; G3+ yarım ağızlı ekip (%40) kotayı zorlanarak tutar / kaçırır. 2P iyi ekip tüm kurulumları G3–G4 sonunda, ortalama ekip G4–G5 başında tamamlar (GDD "G5 tüm istasyon devrede"). Sonsuz modda yine para birikir → ileride kurulum bakım/onarım parçası (yedek halat, filtre) sink'i düşünülebilir.

## 7. UYGULANDI (2026-12-03, publisher onayı; gece kilidi HARİÇ)
- `GameBalance.cs` + `Settings/GameBalance.asset`: baseQuota 620, quotaGrowthPerNight 0.5, quotaMultiplier {0.65,1,1.3,1.6}, valuableCount {8,12,15,18}, wreckItemsMin/Max 1/2, shipSaluteBonus 80.
- `SosDirector.cs` + `Prefabs/Gameplay/EclipseSystems.prefab`: lootByPlayers {3,4,6,7}, perItemBonus 20, fullSetBonus 80.
- `BarrelCatapultBets.cs`: BetNightProfitCap 100, BetOdds deniz 2.5; fiş metni `LocTableBets` cat.bet.cardBody "Denize ×2,5 / Sea ×2.5".
- `StationTypes.cs` PartPrice yukarıdaki tablo (11 kurulum 3855; boru 505, G1 bedava kısa boru sonrası 430); `GameplayTypes.cs` UpgradeCatalog + `CabinSystems.prefab` Shop.offers 280/190/160/240/210/320 (=1400). Metinler fiyatı parametreyle gösteriyor, sabit fiyat yazısı yok.
- Demo G1 kotası: 1P 403 · 2P 620 · 3P 806 · 4P 992. Derleme + `GameBuilder.BuildAllBatch` OK (doğrulama OK; prefab/asset değerleri korundu). Build/2P test yok.

## 8. 3P/4P analizi (2026-12-04, §7 sonrası GÜNCEL değerler)
Kaynak: `GameBalance.cs` = `Settings/GameBalance.asset` (aynı: baseQuota 620, quotaGrowthPerNight 0.5, quotaMultiplier {0.65,1,1.3,1.6}, valuableCount {8,12,15,18}, fuelCanCount {4,5,6,7}, fuelDrainPerSecond {0.20,0.26,0.32,0.38}, maxFuel = startFuel 100; nightDurations/spawnDurationReference/mail* asset'te yok → kod: 1200,1200,1500,1500,1500 sn / 600 sn / posta 200, amiral 500), `SpawnDirector` (sayı × süre/600, `Mathf.RoundToInt` = çifte yuvarlama: 37.5→38, 12.5→12, 17.5→18; %60 gece başı, kalan gecenin %42'sinde), `GameplayRoot.prefab` barrelChance 0.25 (solo 0.1), `FuelCan.prefab` 36 / `FuelBarrel.prefab` 100 yakıt (spawnFull), `GameplayPrefabs.asset` ağırlıkları × `Valuable_*.prefab` baseValue (şişe 25, vazo 60, pusula 45, saat 80, rom fıçısı 70, kristal küre 120, altın çan 150, hazine 230; ±rastgelelik simetrik) → ortalama değer G1 63.3 · G2 74.9 · G3 79.6 · G4 83.7 · G5 87.4.

Sütunlar: **Değerli** = adet × ort. = adadaki toplam (telgraf/enkaz/SOS hariç) · **D/K** = değerli toplam / kota · **+posta** = (değerli + posta gemileri: G1,2,4 200 · G3 400 · G5 900) / kota · **Bidon** = adet / beklenen yakıt (0.75×36 + 0.25×100 = 52/doğum; 1P 42.4) · **Tüketim** = drain × süre (fenerin başlangıç 100'ü düşülmüş ihtiyaç) · **Yakıt payı** = bidon yakıtı / ihtiyaç · **Kişi başı kota**.

| Oyuncu | Gece | Kota | Değerli (adet × ort = toplam) | D/K | +posta | Bidon / yakıt | Tüketim (ihtiyaç) | Yakıt payı | Kişi başı kota |
|---|---|---|---|---|---|---|---|---|---|
| 1P | 1 | 403 | 16 × 63 = 1013 | 2.51× | 3.01× | 8 / ~339 | 240 (140) | 2.4× | 403 |
| 1P | 2 | 604 | 16 × 75 = 1198 | 1.98× | 2.31× | 8 / ~339 | 240 (140) | 2.4× | 604 |
| 1P | 3 | 1008 | 20 × 80 = 1592 | 1.58× | 1.98× | 10 / ~424 | 300 (200) | 2.1× | 1008 |
| 1P | 4 | 1259 | 20 × 84 = 1675 | 1.33× | 1.49× | 10 / ~424 | 300 (200) | 2.1× | 1259 |
| 1P | 5 | 1511 | 20 × 87 = 1747 | 1.16× | 1.75× | 10 / ~424 | 300 (200) | 2.1× | 1511 |
| 2P | 1 | 620 | 24 × 63 = 1520 | 2.45× | 2.77× | 10 / ~520 | 312 (212) | 2.5× | 310 |
| 2P | 2 | 930 | 24 × 75 = 1798 | 1.93× | 2.15× | 10 / ~520 | 312 (212) | 2.5× | 465 |
| 2P | 3 | 1550 | 30 × 80 = 2389 | 1.54× | 1.80× | 12 / ~624 | 390 (290) | 2.2× | 775 |
| 2P | 4 | 1938 | 30 × 84 = 2512 | 1.30× | 1.40× | 12 / ~624 | 390 (290) | 2.2× | 969 |
| 2P | 5 | 2325 | 30 × 87 = 2620 | 1.13× | 1.51× | 12 / ~624 | 390 (290) | 2.2× | 1162 |
| 3P | 1 | 806 | 30 × 63 = 1900 | 2.36× | 2.61× | 12 / ~624 | 384 (284) | 2.2× | 269 |
| 3P | 2 | 1209 | 30 × 75 = 2247 | 1.86× | 2.02× | 12 / ~624 | 384 (284) | 2.2× | 403 |
| 3P | 3 | 2015 | 38 × 80 = 3026 | 1.50× | 1.70× | 15 / ~780 | 480 (380) | 2.1× | 672 |
| 3P | 4 | 2519 | 38 × 84 = 3182 | 1.26× | 1.34× | 15 / ~780 | 480 (380) | 2.1× | 840 |
| 3P | 5 | 3022 | 38 × 87 = 3319 | 1.10× | 1.40× | 15 / ~780 | 480 (380) | 2.1× | 1007 |
| 4P | 1 | 992 | 36 × 63 = 2280 | 2.30× | 2.50× | 14 / ~728 | 456 (356) | 2.0× | 248 |
| 4P | 2 | 1488 | 36 × 75 = 2696 | 1.81× | 1.95× | 14 / ~728 | 456 (356) | 2.0× | 372 |
| 4P | 3 | 2480 | 45 × 80 = 3583 | 1.44× | 1.61× | 18 / ~936 | 570 (470) | 2.0× | 620 |
| 4P | 4 | 3100 | 45 × 84 = 3768 | 1.22× | 1.28× | 18 / ~936 | 570 (470) | 2.0× | 775 |
| 4P | 5 | 3720 | 45 × 87 = 3931 | 1.06× | 1.30× | 18 / ~936 | 570 (470) | 2.0× | 930 |

(Tabloya girmeyen ek gelir: telgraf ödülü ×(1 + 0.2·(oyuncu−1)) → 3P ×1.4, 4P ×1.6 ve 3P+ +1 telgraf; küçük gemi selamı 80 × 2–4; G4 SOS çağrı başı eşya {3,4,6,7} + bonus. Yakıta arıza (boru sızıntısı ×2 tüketim) ve diriltme (−8) dahil değil; boru hattı/depo kurulumu ek yakıt getirir.)

**Yorum (teorik):**
- **Kota oranı oyuncu sayısıyla hafifçe sıkılaşıyor.** Adadaki değerli/kota oranı her gecede 1P → 4P ~%8 düşüyor (G1 2.51 → 2.30, G5 1.16 → 1.06): kota çarpanı (×1.6) eşya çarpanından (18/12 = ×1.5) hızlı büyüyor. 4P G5'te yalnız değerliyle kota için adadaki eşyaların **%95'i** gerekir (posta + amiral 900 ile %72); 3P G5 %91 (%64). Yani 3P/4P G4–G5 **zor** (posta gemisini kaçırmak = kota da büyük ölçüde gider), G1–G2 **kolay** (2P ile aynı rahatlıkta, kişi başı kota daha düşük: 4P G1 248 vs 2P 310).
- **Kişi başı yük 3P/4P'de daha hafif** (4P G5 930 vs 2P 1162 akçe/kişi) ve 4 kişi paralel taşıyor → pratikte sınır taşıma süresi değil, adadaki eşya **tavanı**. §6'daki "%65 toplama" varsayımıyla G5 değerli + posta/amiral: 3P 2157 + 900 = **1.01×**, 4P 2555 + 900 = **0.93×** kota → 4P'de telgraflar şart (§1 formülüyle 4P G5 ≈ 7 telgraf × ort. 95 × 1.6 ≈ 1060 tavan, %65'i ≈ 690 → ~1.11×). Yani 4P G5 "iyi ekip tutar, yarım ağızlı ekip kaçırır"; 2P G5 aynı varsayımla 1703 + 900 = 1.12×, telgrafla (~5 × 95 × 1.2, %65) ≈ 1.29×. G4 (Kör Gece) SOS geliri nedeniyle 3P/4P'de de rahat.
- **Yakıt rahat ama marj azalıyor:** bidon yakıtı / ihtiyaç 2P 2.2–2.5× → 4P 2.0×; 4P'de 18 bidon / 2 dalga, fener 570 sn'de dolu depoyu 4.4 kez tüketir. Bir boru sızıntısı (×2) 4P'de 5–6 bidonu yer. Yakıt darboğaz değil, yine de 4P'de bir kişi sürekli yakıta bakmalı.
- **Öneri (uygulanmadı):** 3P/4P G4–G5'te kotayı tutmak teorik olarak mümkün ama dar; publisher 4P'yi "kaotik ama adil" istiyorsa `valuableCount` 4P 18 → 19–20 ya da `quotaMultiplier` 4P 1.6 → 1.5 düşünülebilir. Karar 4P otomatik QA'nın `EKONOMİ:` satırları (gece başına teslim / adadaki değer oranı) görüldükten sonra.

**Ölçüm aracı (4P QA):** `tools/run-2p-test.ps1 -Players 4 [-StartNight N]` → host log'unda gece sonu `EKONOMİ: oyuncu N, kota Y, kazanç X, değerli toplanan/teslim edilen K adet V akçe (kişi başı), adada görülen değerli, benzin bidonu (+varil, görülen/dökülen yakıt, tüketim), gemiler selam/batma, posta, telgraf` satırı. Not: test kancaları (hızlı sarma, yakıt %60'a indirme, test doğumları) kazanç/yakıt sayılarını bozar; oran için "teslim edilen / adada görülen" kullanın.

**Playtest ölçütü (2P QA):** gece sonu "toplanan değer / adadaki değer" oranını ve kotaya ulaşma dakikasını logla (`[FENER] Gece N bitti` satırına ek). Hedef: kota gecenin %70–85'inde dolsun, G2 sonunda kasa ≈ 4 kurulum.
