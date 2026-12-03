# Builder / Entegrasyon — durum

**Durum: oynanabilir build hazır.** Exe: `Build\FenerBekcileri.exe`. İki kopya (host + IP ile katılan) bağlanıyor, birbirini görüyor, gece oynanıyor, istisna yok.

## Yeniden kurma
- Her şey: `tools/unity-run.ps1 -Method Fener.EditorTools.Build.GameBuilder.BuildAllBatch` (ayarlar + prefab'lar + sahneler + doğrulama). Menü: `Fener/Kur/Her Şeyi Yeniden Kur (Dikkat: sahneleri ezer)`.
- Ayrı ayrı: `BuildPrefabsBatch`, `BuildScenesBatch`, `BuildPlayerBatch` (exe), `BuildEverythingBatch` (hepsi + exe), `ValidateBatch`.
- Kurucu asla kendiliğinden çalışmaz. Tek otomatik şey: proje boş sahneyle açılırsa MainMenu'yü açar (`OpenMainMenuOnFirstLoad`).
- Görsel kontrol: `-Method Fener.EditorTools.Build.SceneShots.RenderBatch -Graphics` → `tools/screens/builder_*.png`.

## Testler
- Editör, Island'dan doğrudan Play (tek başına): `-Method Fener.EditorTools.Build.PlaytestRunner.RunIsland -Graphics` → OK.
- Editör, MainMenu → Tek Başına → Island: `PlaytestRunner.RunMainMenu -Graphics` → OK.
- Exe, iki kopya: `powershell -File tools\run-2p-test.ps1` (host `-autohost -autotest -nomic -nickname Kaptan`, client `-autojoin 127.0.0.1 ...`), loglar `tools/logs/play_host.log`, `play_client.log`, görüntüler `tools/screens/play_*.png`.
- `Scripts/Debug/AutoPlaytest.cs` (Fener.DebugTools): yalnızca `-autotest` ya da `FENER_AUTOTEST=1` ile açılır. Sanal klavyeyle gerçek girdi yolunu kullanır: vardiya çanı (istemci hazır, host başlatır), kapıdan çıkış, NavMesh'le bidona yürüyüp [E] ile tutma, fenere taşıma, [E basılı] dökme, spiral merdivenle lamba odasına tırmanma, istemci host'u takip eder. `-autotest-time`, `-autotest-players`, `-screendir` argümanları var.

## Hierarchy
- MainMenu: `--- NETWORK ---` NetworkBootstrap · `--- ENVIRONMENT ---` Island (IslandLayout.Populate seed 1, oynanış görselleri dahil) · `--- LIGHTING ---` Lighting_Rig (gün batımı), MenuCameraRig/MenuCamera (Wobble+Bob) · `--- AUDIO ---` AudioManager · `--- UI ---` MainMenuUI (UI agent prefab'ı).
- Island: `--- NETWORK ---` NetworkBootstrap (autoStartSoloIfOffline, sadece editör) · `--- ENVIRONMENT ---` Island (Populate seed 1, gameplay görselleri hariç; Wardrobe/Logbook eklenir), StairRamps, NavMesh (NavMeshSurface, `Scenes/Island/NavMesh_Island.asset`) · `--- GAMEPLAY ---` GameplayRoot, Lighthouse, Dock, Cabin (prefab örnekleri), Wheelbarrow, ShoreVolumes · `--- SPAWN POINTS ---` SpawnPoints/{Players 4 (Respawn etiketli), Fuel 20, Valuables 31, Wraiths 12, Crabs 8, Gulls 6, Tools 10 (raf), WreckBeach 12}, ShipRoutes/Main, ShipRocks, ShoreReturnPoints · `--- LIGHTING ---` Lighting_Rig, SceneCamera · `--- AUDIO ---` AudioManager, AudioZone_Cabin, AudioZone_Tower · `--- UI ---` IslandUI.

## Prefab'lar
- `Prefabs/Network/NetworkRoot` (NetworkManager + UnityTransport + ConnectionManager + VoiceNetwork), `NetworkPrefabs.asset` (25 prefab).
- `Prefabs/Player/Player` (CameraRoot/Camera+HandAnchor, BeltAnchor, Voice, Visual=Player_Visual + 8 şapka, GhostVisual + 8 şapka), `PlayerCorpse`.
- `Prefabs/Items/`: FuelCan, FuelBarrel (45 kg, 2 kişi), 8 Valuable_* (değer 25–230, kırılganlık, kütle, parıltı FX), Lantern, Flare, Wrench, Wheelbarrow.
- `Prefabs/Enemies/`: FogWraith, Seagull (gölge), Crab, KeeperBird, Ship.
- `Prefabs/Gameplay/`: GameplayRoot, LighthouseSystems, DockSystems (açık üstlü teslim sandığı), CabinSystems (çan, dükkân, hazırlık panosu, 3 değiştirici panosu, güvenli bölge, veranda lambası ışığı). `Surfaces/PM_Wood|Stone|Sand`.
- `Settings/GameBalance.asset`, `Settings/GameplayPrefabs.asset`.

## Başkalarının kodunda yapılan minimal düzeltmeler (yorumlu `[BUILDER FIX]`)
1. `Network/ConnectionManager.cs` EnsurePlayerSpawned: uzak istemcinin kendi oyuncusu (0,0,0)'da, yani denizde doğuyordu (sahip-otoriter NetworkTransform). Doğumdan sonra sahibe TeleportServer gönderiliyor ve 1 sn sonra tekrar kontrol ediliyor.
2. `Audio/MusicController.cs`: kopya MusicController'da `Destroy(this)` başarısız oluyordu (AmbienceController [RequireComponent]). Bu yüzden MainMenu→Island geçişinde her karede NullReferenceException atılıyordu. Artık kopya `enabled=false` ile kapatılıyor, Step'e null koruması eklendi.

## Bilinen sorunlar / notlar
- Katman 11 adı "Sea": Unity'nin yerleşik 4 numaralı katmanı zaten "Water" adını kullanıyor. Kod sabiti `Layers.Water = 11` değişmedi.
- Exe pencereleri `-screen-width 1280 -screen-height 720` verilse de 2560x1440 açıldı. Önceki pencere boyutu kayıt defterinden gelmiş olabilir.
- Bir koşuda taşınan bidon sprint sırasında elden kaydı (Grabbable carryBreakDistance). Bot ikinci bidonu aldı, ama o da yakıt ağzına varmadan düştü. Diğer 4 koşuda dökme başarılıydı. Taşıma hissi gözden geçirilmeli. AutoPlaytest bunu artık FAIL sayar.
- `PlayerCosmetics.ApplyColor` property block'u tüm alt mesh'lere uyguluyor. Gömleğin de boyanması gerekirdi, ama ekran görüntülerinde çizgili gömlek doğru görünüyor (shader vertex rengini koruyor olabilir).
- Aynı makinede iki kopya aynı yerel profili paylaşıyor; bu yüzden renk/şapka aynı (renk 7, Kasket).
- Lantern.Update bir kez "NetworkVariable is written to, but doesn't know its NetworkBehaviour yet" uyarısı verdi (Lantern.cs:112). Zararsız.
- Relay davet kodu test edilmedi: proje Unity Cloud'a bağlı değil. IP ve tek başına yolu çalışıyor.
