# UI agent — durum

**Durum: İLK SÜRÜM BİTTİ.** Proje derleniyor. Prefablar: `Assets/Game/Prefabs/UI/MainMenuUI.prefab`, `IslandUI.prefab`, `UISkin.asset`.

## Komutlar (tools/unity-run.ps1 -Method ... -Graphics)
- `Fener.EditorTools.UIBuild.UIBuilder.BuildPrefabsBatch` — prefabları kurar (dokular eksikse üretir).
- `Fener.EditorTools.UIBuild.UIGen.BuildBatch` — Gen dokuları + modellerden ikonlar (Graphics ister).
- `Fener.EditorTools.UIBuild.UIPreview.Render` / `BuildAndRender` / `FullBatch` — `tools/screens/ui_*.png` (22 çekim, 16:9 + 16:10 + 21:9).
- Menü: `Fener/UI/Build UI Prefabs`, `Fener/UI/Generate UI Textures`.

## Builder sözleşmesi
`UIBuilder.BuildMainMenuUI(Transform parent)`, `UIBuilder.BuildIslandUI(Transform parent)` → gerçek GameObject hiyerarşisi + sahnede yoksa EventSystem (InputSystemUIInputModule). Prefablar da çalışma anında EventSystem yoksa `UIEventSystemGuard` ile oluşturur.
Ana menü sahnesindeki kameraya `Fener.UI.MenuCameraDrift` eklenmeli (isteğe bağlı `lookAt` = fener).

## Dosyalar
- Runtime `Scripts/UI/` (Fener.UI): UIStrings (TÜM metinler), UIStyle (palet, FontProvider, UISound, UIClock, Spring), UIFont, LetterSpacing, InkJitter, UISkin, UIWidget, UIScreen, PaperPanel, BrassButton, InkMenuItem, ArrowSelector, InkToggle, BrassSlider, CodeEntry, UIEventSystemGuard, MainMenuController, MenuCameraDrift, TelegramStrip, WardrobePanel, WardrobePreview, SettingsPanel (+MicTester), MicTesterPump, LoadingCurtain, IslandUIController, HudController, HudViews, HudWorldViews, ShopScreen, VoteBoard, ResultsScreen, LetterScreen, PauseScreen, PlayersPanel, ConfirmDialog.
- Editor `Scripts/Editor/UI/`: UIRaster, UIGen, UIBuildKit, UIBuilder, UIPreview.
- Dokular `Textures/UI/Gen/` (68 sprite; model ikonları G_Icon_*).

## Fontlar
Çalışma anında OS'tan: Georgia (başlık/defter), Bahnschrift (sayı/damga), Courier New (daktilo), Segoe Print (el yazısı). Prefab'ta yedek LegacyRuntime kayıtlıdır; görünüm daima `UIFont` ile sistem fontu.

## Bağlantılar
- Menü: ConnectionManager (StartHostRelay/StartHostIP/StartSolo/JoinByCode/JoinByIP, OnStatus → telgraf, ConsumeMenuMessage → BİLDİRİ notu, GetLocalIPv4), LocalProfile (ad/renk/şapka), AmbienceController.SetMood(Menu).
- HUD: NightManager (Fuel01, LampOn, OutTimer, ClockHours, NightEarnings/Quota/QuotaReached, Strikes, TeamMoney, ActiveModifier, ReadyCount), ObjectiveTracker.Current, PlayerController.Local (Interactor prompt/hold, Carry hint/charge, Stamina01, Inventory slotları, Lantern pili, Ghost bekleme), VoiceCapture.Local, GameSettings.PushToTalk, GameplayEvents.OnToast/OnColdWater, FloatingTextEvents, PingSystem.OnPing, RogueWave, ModifierSystem, ConnectionManager.JoinCode, oyuncu etiketleri (IsTalking, IsGhost).
- Ekranlar: OnShopOpenRequested/OnPurchaseResult → ShopScreen; OnNightResult/OnPhaseChanged → ResultsScreen (+VoteBoard: RequestVote/RequestHostPick, sezon mektubu), GameOver → Kovuldunuz mektubu; RequestContinue (host); Esc mola, Tab bekçi listesi (VoicePlayback.SetMuted, Kick + onay); LeaveToMenu (onaylı). InputBlocker ile imleç serbest.
- Geçiş perdesi (LoadingCurtain) DontDestroyOnLoad, ConnectionManager.OnStateChanged + sceneLoaded; 25 sn güvenlik zaman aşımı.

## HUD sadeleştirme turu (yayıncı geri bildirimi)
- HUD öğeleri ~%20–30 küçük, köşelere yapışık (taban ölçekleri builder'da; kullanıcı ölçeği `UIPrefs.HudScale` ile çarpılır, köşe konumları da ölçeklenir).
- Hedef notu: varsayılan tek satır (en acil); Tab basılıyken veya yeni hedef geldiğinde 4 sn tam liste (en fazla 3). Not: Tab'a basmak ayrıca bekçi listesini aç/kapa yapar.
- Telgraf bildirimleri: tek satır küçük şerit, en fazla 2, en yenisi üstte, ~4 sn sonra solar; kota fişinin altında sağ kenarda.
- İpucu tek satır: "[E] Dişliyi çevir · basılı tut"; taşıma ipucu altta zeminsiz küçük yazı.
- Ayarlar → Görüntü: "Arayüz boyutu" (%70–120, varsayılan %90, canlı) ve "Arayüzü gizle (F1)" (HUD canvas kapanır). `UIPrefs` (Fener.UI).

## Bilinen sınırlamalar / notlar
- Play modda uçtan uca (gerçek ağ) test edilmedi; önizleme edit modunda demo verisiyle alındı.
- İsim etiketleri dünya konumuna bağlı ama ekran-uzayında çizilir (net okunurluk, mesafe ile küçülür, duvar arkasında gizlenir).
- Oylama panosu sonuç ekranında; kulübe evresinde oy fiziksel panolardan (HUD'da önde olan koşul gösterilir).
- Renk paleti: oyun `PlayerCosmetics.Palette` kullanıyor, `PlayerModelInfo.OverallColors` farklı — UI ilkini kullanır (Art/Core birleştirmeli). PlayerCosmetics MPB'yi submesh vermeden uyguluyor (gömlek de boyanabilir).
- Mikrofon testi menüde kendi Microphone kaydını yapar; oyunda VoiceCapture seviyesini gösterir.
- İngilizce: metinler UIStrings'te; oyun sistemlerinden gelen metinler (bildirim/hedef/katalog) onların dosyalarında.
