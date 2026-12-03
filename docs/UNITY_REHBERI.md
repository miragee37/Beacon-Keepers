# Keep It Lit! — Unity'de Nereden Ne Değişir? (Kısa Rehber)

> Kural: Agent'lar çalışırken Unity editörünü KAPALI tut. Sen açıp değişiklik yaptıysan, sonraki oturumda bana "şunu değiştirdim" de — sahneleri yeniden kurarken ezilmesin.

## Açmak / oynamak
1. Unity Hub → **oyundeneme** → aç.
2. Project: `Assets/Game/Scenes/MainMenu.unity` çift tıkla → ▶ Play → "Vardiyayı Aç" → "Tek Başına".
3. Direkt adayı denemek: `Assets/Game/Scenes/Island.unity` → ▶ Play (otomatik tek başına başlar).

## En güvenli ayar yerleri (sahne yeniden kurulsa da KORUNUR)
| Ne | Nerede |
|---|---|
| Gece süresi, yakıt tüketimi, kota, hortlak sayısı, eşya sayıları, oyuncu sayısına göre ölçek | `Assets/Game/Settings/GameBalance.asset` (Inspector'da Türkçe açıklamalı) |
| Eşya değeri / kırılganlık / ağırlık | `Assets/Game/Prefabs/Items/` → prefab seç → `ValuableItem` / `Grabbable` |
| Hortlak, martı, yengeç davranışı | `Assets/Game/Prefabs/Enemies/` |
| Sesler (ses seviyesi, hangi dosya) | `Assets/Game/Settings/SfxLibrary.asset` |
| Oyuncu hızı, zıplama, stamina | `Assets/Game/Prefabs/Player/` → `PlayerController` |
| Hangi eşya ne sıklıkla çıkar | `Assets/Game/Settings/GameplayPrefabs.asset` |

## Sahnede (Hierarchy) — dikkatli
`Island.unity` içinde gruplar: `--- ENVIRONMENT ---`, `--- GAMEPLAY ---`, `--- SPAWN POINTS ---`, `--- LIGHTING ---`, `--- AUDIO ---`, `--- UI ---`.
- `SpawnPoints/Fuel`, `/Valuables`, `/Wraiths`... altındaki boş objeleri taşıyarak eşya/düşman çıkış yerlerini değiştirebilirsin.
- ⚠️ Menüdeki `Fener/Kur/Her Şeyi Yeniden Kur` sahneleri baştan kurar → elle yaptığın sahne değişiklikleri GİDER. Basma (ya da önce bana sor).

## Klasörler
`Scripts/` (kod: Core, Network, Player, Voice, Items, Gameplay, AI, UI, Audio, Visual) · `Models/` · `Materials/` · `Shaders/` · `Textures/` · `Audio/` · `Prefabs/` · `Scenes/` · `Settings/`

## Arkadaşlarınla oynamak
`KeepItLit_Beta_0.3` klasörünü (tamamını) zip'le, arkadaşlarına gönder. Sen "Vardiyayı Aç → Davet Kodu", onlar "Bir Fenere Katıl" → 6 haneli kod.
Fotoğraflar: P → `Resimler\Keep It Lit\`. İlk gece rehberini F2 ile geçebilirsin.
