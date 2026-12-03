# Art / Tech-Art ilerleme notu

## Yeniden üretme
- Tüm varlıklar: `tools/unity-run.ps1 -Method Fener.EditorTools.Art.ArtBuild.BuildAll` (idempotent, GUID'ler korunur). Menü: `Fener/Art/Build All`.
- Önizleme ekran görüntüleri: `-Method Fener.EditorTools.Art.ArtPreview.Render -Graphics` (veya `BuildAndRender`) → `tools/screens/art_*.png`.

## Bitti
- **Shader'lar** (`Assets/Game/Shaders`, elle HLSL, URP 17 Forward+): `Fener/VertexColorLit` (vertex rengi × `_BaseColor`, gölge, sis, SSAO, rüzgâr, rim, çift yüz), `Fener/Water` (CPU ile aynı 4 dalga, düz gölge, derinlik rengi, kıyı + tepe köpüğü, fresnel, ay parıltısı, ek ışıklar), `Fener/LightBeam`, `Fener/Ghost`, `Fener/Wraith` (dither, çözülme, donma), `Fener/Sky` (gece/gün batımı, yıldız, ay, bulut), `Fener/Glass`, `Fener/Particle`.
- **Mesh araç seti** (`Scripts/Editor/Art/MeshBuilder.cs`): kutu, pahlı kutu, silindir/koni, lathe, tube, icosphere+gürültü, extrude (kulak kırpma), torus, plank, rod, matris yığını, alt-mesh slotları, Deform, sahte AO (alt kısımlar maviye kayarak koyulaşır), collider üretimi.
- **Modeller** (113 mesh, `Assets/Game/Models/...`): ada arazisi (+collider) ve deniz ızgaraları, fener (yürünebilir spiral merdiven rampası collider'ı, balkon, lamba odası, kubbe) + ayrı mercek, kulübe (çökük çatı, veranda, baca, açık kapı, iç mekân), ambar, iskele, 5 çam + 2 kuru ağaç, 5 kaya, çalı, 3 çimen, mantar/kütük/devrik gövde, tüm prop'lar ve mobilya, oynanış objeleri (hareketli parçaları ayrı), 13 eşya, oyuncu parçaları + 8 şapka, hortlak, martı, yengeç, bekçi kuşu, hayalet, gemi, kayık, enkaz.
- **Malzemeler** (37), **Volume profilleri** `Settings/Volumes/Night.asset`, `Dusk.asset`; URP: gölge mesafesi 120, 4 kaskad, 4096 gölge haritası, SSAO ayarlı.
- **Prefab'lar** (`Prefabs/Environment`, layer 12, collider'lı), `Visual/` görsel rig'ler, `FX/` parçacıklar, `LighthouseBeam`, `Sea`, `Lighting_Rig`.
- **Runtime** (`Scripts/Visual`): ArtLibrary, IslandAnchors (+Lighthouse/Cabin/Barn/DockSpec), IslandShape, PlayerModelInfo, LightBeam, DayNightLighting, WaterSurface, Billboard, Wobble, Bob, RotateSpin, Flicker, GhostVisual, WraithVisual, ParticlePresets, RendererTint.
- **IslandLayout.Populate(root, seed[, includeGameplayProps])**.
- **UI sprite'ları** (`Textures/UI`, Sprite import, 9-slice kenarlı): PaperPanel, StampRing, BrassButton Normal/Hover/Pressed, Keycap, GaugeDial + GaugeNeedle, PocketWatch + akrep/yelkovan, Emblem (kırmızı) + Emblem_Navy.

## Cila turu (studio head review) — tamamlandı, BuildAll çalıştı
- Su: ışıklandırma için analitik yumuşak dalga normali (geometri düz gölgeli kalır), spekülar sınırlı + gürültüyle kırılmış parıltı; kıyı köpüğü yumuşak, kırık bant.
- Zemin: düşük frekanslı kuru çimen / yosun / toprak lekeleri; patika kenarı gürültülü; yeni modeller Pebbles_A, Pebbles_Beach, Flowers_Patch (soluk), Driftwood, Shells; IslandLayout'ta `Nature/GroundDressing` (çimen kümeleri, çiçek tarlaları, patika kenarı çakılları, kumsal kabuk/odun).
- Çam: katman eğimi artık katmanın kendi tabanı etrafında (üst katmanların kopması düzeldi), ayrı tepe konisi kaldırıldı; +PineTree_D/E; ağaç/kaya örneklerine RendererTint ile ton farkı.
- Gece: daha koyu gökyüzü, daha güçlü ay, kontrast 22, ağaçlarda ay kenar ışığı (Mat_Foliage rim), sıcak lamba camları (Mat_LampGlow emisyon 3.2).
- Gün batımı: Fener/Sky `_HorizonHaze` ufukta sis rengine karışır (sert ufuk çizgisi yok).
- Kulübe iç ışığı nötrleştirildi, kilim yenilendi; mercek/lamba odası parlaklığı düşürüldü.

## Eksik / sonraki adımlar
- Kulübe içi gün batımında hâlâ sıcak/kırmızımsı (ahşap paleti); istenirse iç duvarlar açık boyalı yapılabilir.
- Daha fazla ekran görüntüsü iterasyonu: eşya dizilimi kamerası, iç mekân rengi (gün batımı ışığı içeride biraz fazla kırmızı).
- Karakter animasyonu yok (parçalar ayrı; kod tarafı yürütür).

## Bilinen sorunlar
- Vertex renkleri sRGB saklanır, shader'da lineer'e çevrilir (kendi shader'larımız dışında bir shader kullanılırsa renkler soluk görünür).
- MaterialPropertyBlock kullanan renderer'lar SRP Batcher'dan çıkar (oyuncu tulumu, ton verilmiş ağaçlar) — PC için sorun değil.
- `WaterSurface.GetWaveHeight` sahnede WaterSurface yoksa varsayılan dalgaları kullanır (mesafe sönümü olmadan).
