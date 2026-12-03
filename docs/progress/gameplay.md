# Gameplay + AI — durum

**Durum: BİTTİ.** Proje derleniyor. `tools/unity-run.ps1 -Method Fener.EditorTools.GameplayTest.Run` → `[FENER] GameplayTest OK`, exit 0, istisna yok.

## Test kapsamı (GameplayTest)
Bellekte sahne + geçici prefab'lar (iş bitince silinir), tek başına host. Test edilenler:
- Kulübe evresi ve raf aletleri
- Gece başlangıcı: kota, dolu yakıt, eşya ve bidon doğumu, solo Bekçi Kuşu
- Yakıt tüketimi ve FuelIntake ile yakıt dökme (bidon boşalınca yok olur)
- GearJam: ışın durur; tamir edilince yeniden döner
- PipeLeak: kaygan birikinti oluşur
- DeliveryChest: teslim edilen +45 akçe kazanca eklenir
- Hortlak: el feneri ışığında donar ve kıpırdamaz; karanlıkta yakalar → oyuncu hayalet olur
- Ruh Çanı ile diriltme (−8 yakıt)
- Herkes hayalet → ihtar, kazancın %50'si korunur; ResultData ve rapor satırları doğru
- Gece sonunda temizlik
- Dükkân: satın alma, aynı şeyi ikinci kez alamama, botlar
- Büyük depo → azami yakıt 125
- Gemi: selam (+40) ve kaza (4–8 enkaz)
- Yengeç: uyarır, kıstırır, tekmelenince uçar
- Martı: eşyayı kapar, tokatlanınca bırakıp kaçar
- Şafakta başarı, değiştirici önerisi, oy → değiştirici uygulanır ve gece sonunda sıfırlanır
- Kota tutmazsa ihtar; fener sönerse ihtar → 3. ihtarda Kovuldunuz → koşu sıfırlanır

## Dosyalar
- `Scripts/Gameplay/` (Fener.Gameplay):
  - Durum ve evreler: NightManager, ResultData, GameplayTypes (enum'lar + Türkçe kataloglar), GameplayEvents, ObjectiveTracker, Achievements, GameplayModifiers
  - Fener: Lighthouse, FuelIntake, ReviveBell
  - Arızalar: Breakdown (temel sınıf), GearJam, SootyLens, PipeLeak, FogHornBroken, BreakdownDirector
  - Gemiler ve teslim: Ship, ShipManager, DeliveryChest
  - Doğurma: SpawnDirector, GameplayPrefabs (SO)
  - Kulübe: Shop, ModifierSystem, ModifierBoard, ShiftBell, ReadyBoard
  - Dünya: SafeZone, SlipperyZone, RogueWave, OceanBounds
- `Scripts/AI/` (Fener.AI): AIMotor (NavMesh varsa onu kullanır, yoksa basit yönlendirme), FogWraith, Seagull, Crab, KeeperBird
- `Scripts/Editor/Gameplay/GameplayTest.cs`
- GameBalance.cs değiştirilmedi.

## Builder için sahne yapısı (Island)
- **`--- GAMEPLAY ---`**
  - **GameplayRoot** — NetworkObject + NightManager + ModifierSystem + RogueWave + SpawnDirector + BreakdownDirector + ShipManager + OceanBounds
    - SpawnDirector.prefabs = GameplayPrefabs.asset
    - RogueWave.shoreVolumes = kıyı tetik kutuları (isteğe bağlı)
    - ShipManager.route / checkpoint / rocks — isteğe bağlı. Yoksa `ShipRoutes/Main` aranır, o da yoksa IslandAnchors kullanılır.
  - **Lighthouse** — NetworkObject + Lighthouse (beamVisual = LightBeam, lampLight, litObjects). Altında:
    - FuelIntake (tetik collider)
    - GearJam (crankHandle)
    - SootyLens
    - PipeLeak (puddle = SlipperyZone; boşsa otomatik)
    - ReviveBell (roomVolume = lamba odası tetik kutusu, revivePoint, bellVisual)
    - SafeZone (kule içi)
  - **Dock** — NetworkObject + DeliveryChest (depositVolume tetik kutu, lid). Altında FogHornBroken.
  - **Cabin** — NetworkObject. Altında:
    - ShiftBell (bellVisual)
    - Shop
    - ReadyBoard (readyMarkers)
    - 3× ModifierBoard (optionIndex 0/1/2)
    - SafeZone (kulübe hacmi)
- **`--- SPAWN POINTS ---`** — `SpawnPoints/` altında: Players, Fuel, Valuables, Wraiths, Crabs, Gulls, Tools (raf), WreckBeach. Ayrıca `ShipRoutes/Main` (çocuk noktalar). Veya SpawnDirector alanlarına doğrudan atanabilir.
- Her etkileşim collider'ı bir NetworkObject altında olmalı.
- Arıza `interactCollider`'ı ayrı bir tetik olmalı. Arıza yokken kapatılıyor; fiziksel collider verilirse içinden geçilir.

### GameplayPrefabs alanları
Hepsi NetworkManager prefab listesine de eklenmeli.
- Yakıt: fuelCan, fuelBarrel
- Değerli eşyalar: valuables, wreckValuables — liste girdisi: prefab, weight, minNight, weightPerNight
- Aletler: lantern, wrench, flare
- Canlılar ve gemi: fogWraith, seagull, crab, keeperBird, ship

### Canlı / gemi prefab gereksinimleri
| Prefab | Bileşenler | Not |
|---|---|---|
| Wraith | NetworkObject + NetworkTransform + AIMotor + FogWraith (+ WraithVisual) | Collider'lar tetik yapılır; pivot ayakta |
| Crab | NetworkObject + NetworkTransform + Rigidbody + AIMotor + Crab (claws) | Collider tetik değil |
| Seagull | NetworkObject + NetworkTransform + Seagull (shadow, wings) | Kinematik Rigidbody + tetik olmayan collider; tokatlanabilsin diye |
| KeeperBird | NetworkObject + NetworkTransform + KeeperBird (+ Light) | |
| Ship | NetworkObject + NetworkTransform + Ship | hullVisual = ilk çocuk; shipLights |

- Katmanları kod kendisi ayarlar: düşmanlar Enemy katmanı.

## UI için API
**Olaylar**
- `NightManager`: `OnPhaseChanged(prev, cur)`, `OnNightResult(ResultData)`; ayrıca `LastResult`
- `GameplayEvents`:
  - Bildirim: `OnToast` (+ `RecentToasts`)
  - Dükkân ve değiştirici: `OnShopOpenRequested(Shop)`, `OnPurchaseResult`, `OnModifierVoteChanged`, `OnModifierApplied`
  - Arıza ve gemi: `OnBreakdownStarted/Repaired`, `OnShipApproaching/Saluted/Crashed`
  - Teslim ve dalga: `OnDelivered`, `OnRogueWaveWarning/Hit`
  - Diğer: `OnColdWater`, `OnAchievementUnlocked`, `OnLampChanged`, `OnQuotaReached`, `OnMidnight`
- `ObjectiveTracker.Current` / `OnChanged` / `Primary`

**NightManager özellikleri**
- Evre ve gece: Phase, NightNumber, SeasonComplete, IsEndless
- Saat: ClockText, TimeOfNight01, SecondsUntilDawn
- Yakıt ve fener: Fuel01, MaxFuel, LampOn, OutTimer01
- Para ve kota: TeamMoney, NightEarnings, Quota, QuotaReached
- İhtar: Strikes, MaxStrikes
- Diğer: ActiveModifier, OwnedUpgrades, ShipsSaved/Crashed, PhaseSecondsRemaining, ReadyCount, AllReady, IsReady(id)

**Komutlar**
- NightManager: `RequestContinue()` (host), `RequestStartNight(force)` (host), `RequestSetReady(bool)`
- Shop: `Offers`, `PriceOf`, `CanBuy(u, out reason)`, `RequestPurchase(u)`
- ModifierSystem: `HasOffer`, `GetOffer(i)`, `GetVotes(i)`, `GetVoteOf(id)`, `RequestVote(i)`, `RequestHostPick(i)`
- Arızalar: `Breakdown.All` (ObjectiveText, Progress01, HolderCount)
- Diğer: `Ship.All` (IsApproaching, EtaSeconds), `ReviveBell.GhostsInRoomCount`, `RogueWave.IsIncoming / SecondsUntilImpact`

**ResultData**
- Alanlar: `Header`, `StampText`
- Yardımcılar: `ReportLines()`, `GetAwards()`, `TryGetPlayer(id)`

## Bilinen sınırlamalar
- **Fener süpürme ışını:** Oyun tarafındaki ışık konisi kule tabanının 6 m üstünden çıkar (110 m, 24°, −8°). Görsel ışın 23 m'den geçer. Ada üzerinde ayar gerekebilir (Lighthouse alanları).
- **İki istemcili test:** Gerçek iki istemcili ağ testi yapılmadı. Sadece host yolu doğrulandı.
- **Hareket:** NavMesh pişirilmezse AI basit yönlendirmeyle yürür. Engelden kaçınması basittir.
- **Sağlam Botlar:** `GlobalSpeedMultiplier` ile tüm hızları arttırır, sadece koşuyu değil.
- **Değiştirici görselleri:**
  - Fırtına'da sadece yağmur ambiyansı açılır ve olay yayınlanır. Görsel yağmuru Visual agent yapmalı.
  - Ay Işığı gece karışımını 0.72 yapar.
  - Kalın Sis sis yoğunluğunu ×1.8 yapar.
- **En uzun düşüş:** Sunucu, oyuncu konumundan tahmin eder.
- **Gece ortası katılım:** Gece sırasında katılan oyuncuya otomatik alet verilmez. Raf sadece kulübe evresinde dolar.
- **Yerelleştirme (yapılmadı):** Oyuncuya görünen metinler çoğunlukla GameplayTypes kataloglarında ve ResultData/ObjectiveTracker içinde. Bazı bildirimler hâlâ bileşenlerde dağınık; bunlar bir `Strings` sınıfına toplanmalı.
