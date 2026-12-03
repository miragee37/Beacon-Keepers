# Core / Network / Player / Voice / Items — durum

## Test durumu
- Proje derleniyor. `Fener.EditorTools.CoreSelfTest.Run` → **OK**: μ-law gidiş-dönüş, kodek SNR 37 dB, GameBalance ölçekleme, LightSource, payload.
- `Fener.EditorTools.NetSmokeTest.Run` → **OK**: play mode'da tek başına host. Test edilenler: oyuncu doğuşu, zemine oturma, sahip kamerası, kutu tutma (1.37 m kalktı), fırlatma, envantere fener ekleme ve otomatik seçme, fener ışığının koniyi aydınlatması, hayalet olma (katman ve alet düşürme dahil), dirilme ve ışınlanma, yere serilip ayağa kalkma, ses tamponu.

## Bitenler (Assets/Game/Scripts/)
- Core: IInteractable (+IHoldInteractable, IHittable, HitInfo, GamePhase), GameBalance (SO), LocalProfile, GameSettings, Sfx köprüsü, Layers/FenerUtil/FloatingTextEvents, InputBlocker, LightSource.
- Network: ConnectionManager (Relay, IP, solo, approval, kick, komut satırı), ConnectionPayload, NetworkBootstrap.
- Player: GameInput, PlayerController, PlayerLook, PlayerInteractor, PlayerCarry, PlayerRagdoll, PlayerLife, PlayerCorpse, GhostPowers (+PingSystem), PlayerInventory, PlayerCosmetics, PlayerEmotes.
- Voice: VoiceCodec, VoiceCapture, VoiceNetwork, VoicePlayback.
- Items: Grabbable, ValuableItem, FuelContainer, ToolItem, Lantern, Flare, Wrench, HitResolver.
- Editor/Core: CoreSelfTest, NetSmokeTest.

## Eksikler
- Wheelbarrow (isteğe bağlıydı) yapılmadı.
- Gerçek 2 istemcili test (Relay ya da IP) henüz yapılmadı. Sadece host yolu doğrulandı. Relay, projenin Unity Cloud'a bağlanmasını gerektirir.
- Ses kodek ve tampon birim olarak test edildi. Gerçek mikrofonla uçtan uca test edilmedi.

## Bilinen notlar
- Ağ kökü için `NetworkBootstrap` + NetworkRoot prefab yaklaşımı kullanılmalı. Sahneye doğrudan NetworkManager koymayın: menüye dönünce ikinci kopya oluşur.
- Merdivenlere görünmez rampa collider konulmalı. Basamak yardımı sadece 0.35 m'ye kadar çalışır.
- Para metinleri "akçe" kullanır (ValuableItem).
- Assembly Definition (asmdef) kullanılmıyor. Her şey Assembly-CSharp içinde. Diğer agent'lar asmdef eklememeli.
- İstatistikler `ModifyStats(save:false)` ile birikir ve çıkışta kaydedilir. Gameplay gece sonunda `LocalProfile.Current.Save()` çağırmalı.
