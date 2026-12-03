# QA / Hata düzeltme — durum (2026-11-19)

**Durum: ALFA build hazır.** `Build\FenerBekcileri.exe` (BuildEverythingBatch, doğrulama OK). Tam döngü 2 kişilik test IP ile ve **Unity Relay davet koduyla** geçti; istisna/hata 0.
Değişiklikler kodda `[QA FIX]` / `[QA]` yorumlu. Unity Cloud kimlikleri (cloudProjectId/organizationId) her build sonrası korunuyor (kontrol edildi).

## Hata listesi
| # | Hata | Durum | Nasıl | Doğrulama |
|---|---|---|---|---|
| 1 | Ağaçların içinden geçme | ✅ | `ArtPrefabs`: gövde kapsülü görünen gövde+kök kalınlığında (eski 0.18–0.3 m → ~0.45–0.55 m), alçak dallı çamlara (dal < 1.9 m) dal örtüsünün iç yarısına sekizgen collider (2 döndürülmüş kutu). Katman 12 korunuyor, NavMesh yeniden pişiriliyor. | Oto-test: `ağaçlar: 301, katman 12 + kapsül collider: 301, gövdesinde NavMesh olan: 0`; oyuncu gövdeye 4 sn yürüdü: `en fazla 2,13 m yaklaştı` (play_host_08_tree_bump) |
| 2 | Boş gri bildirim şeritleri | ✅ | `ToastFeedView.Step`: çıkan şerit hedefi `offscreenX*0.5` idi → %17 opaklıkla takılı kalıyordu. Artık tam dışarı kayıp kapanıyor; boş metinli şerit gizli. | Yeni ekran görüntülerinde boş şerit yok |
| 3 | Görev notu "..." ile kesiliyor | ✅ | Daralmış not da kaydırıyor (≤2 satır), `ObjectiveTracker` metinleri kısaltıldı ("Kota 0/150 akçe: eşyaları iskeledeki sandığa"). | play_host_* üst sol |
| 4 | Renk tüm gövdeyi boyuyor / iki palet | ✅ | `PlayerCosmetics`: çok malzemeli gövdede MPB sadece alt-mesh 0'a (tulum). `Palette`/`ColorNames` artık `PlayerModelInfo.OverallColors` (tek kaynak; gardırop + HUD aynı). Antrasit → Turkuaz (gece görünmüyordu). | play_client_01_see_other: çizgili gömlek beyaz/lacivert, tulum turkuaz |
| 5 | Taşınan eşya koşarken düşüyor | ✅ | GameBalance (asset + varsayılan): yay 140→200, sönüm 18→22, ivme 90→140, kopma mesafesi 2.6→3.6 m; `Grabbable`: 1.4 sn uzak kalırsa ya da 2× eşik aşılırsa kopar (eski 0.6 sn). Yere serilme/hayalet hâlâ düşürür. | İstemci bidonu ~40 m koşarak fenere taşıdı (her koşuda), host vazoyu iskeleye taşıdı |
| 6 | Lamba odasında mercek ekranı dolduruyor | ✅ | Mercek 0.8×; merceğin çevresine pirinç korkuluk (görsel) + r=1.12 m collider (2.6 m yüksek) → kamera merceğe ≥0.9 m. Ruh Çanı diriltme noktası korkuluğun dışına alındı. | play_host_10_lamp_room, ghost/revive adımları |
| 7 | Exe -screen-width/height yok sayıyor | ✅ | `GameSettings.Init`: komut satırında -screen-*/-popupwindow/-window-mode varsa ekran ezilmiyor. İlk açılış varsayılanı: pencere 1600×900 (ekran küçükse %85). | Test pencereleri 1280×720 açıldı (ekran görüntüleri 1280×720) |
| 8 | İki kopya aynı profil | ✅ | `-profile <ad>` → `profile_<ad>.json`; yeni adlandırılmış profil ada göre sabit renk/şapka alır. run-2p-test `qa_host`/`qa_client` verir. | Log: `Kaptan renk7 şapka1`, `Tayfa renk0 şapka0` |
| 9 | Lantern.cs NetworkVariable uyarısı | ✅ | NetworkVariable'ın davranışı bağlanmadan yazılmıyor (`GetBehaviour()` kontrolü). | Tüm koşu loglarında uyarı yok |
| 10 | KOTA TAMAM damgası ihtar kutularına biniyor | ✅ (kısmen) | Damga kutuların sağına alındı, küçültüldü. | ui_hud_ghost.png: kutular açık; **damga fişin sağ kenarından biraz taşıyor (kozmetik, kaldı)** |
| 11 | Doğumda duvara bakma | ✅ | Doğum noktaları odanın ortasına bakıyor (SceneFactory); şafakta kulübeye dönüş/diriltme de aynı yön (`NightManager.SpawnFacing`). Ek: dolu doğum noktasına (birinin içine) doğurma engellendi (`ConnectionManager.DefaultSpawnPose`). | play_host_00_spawn, play_host_15_hub_after_night |
| 12 | Gece ortası katılana alet yok | ✅ | `SpawnDirector`: gece katılan oyuncuya 2 sn sonra raftaki boş fener ya da yeni fener doğrudan envantere. | `-Scenario latejoin`: `GEÇ KATILAN: fener verildi`, late_client_02_latejoin_lantern.png |
| 13 | Kulübe önü / iskele başı boş | ✅ | Yeni prop'lar (PropsGen, Art Bible paleti): RopeCoil, Bucket, LobsterTrap, Oars, FishingNet + sandık/varil; IslandLayout'ta kulübe önü kumluğa ve iskele ucuna yerleşim (yürüme yolu x≈0 açık). | play_client_03_two_person_carry (kova, sepet görünür) |

### Testte bulunan ek hatalar (düzeltildi)
- **Sonuç ekranı görünmüyordu** (önemli): `ResultsScreen` sarsıntı için `sheet` (= PaperPanel) konumunu ilk karede, panel ekran dışındayken yakalayıp her kare yazıyordu → rapor ekran dışında kilitli. Artık sadece sarsıntı anında. (play_host_14_results)
- **Relay/servis hata mesajları**: panelde servis kapalıysa Türkçe ne yapılacağını söylüyor ("Unity Cloud panelinde Relay ve Lobby'yi aç… Şimdilik IP ile bağlanabilirsin"). Bu projede servisler açık; Relay çalıştı.
- Oto-test: arka planda (IgnoreFocus) gerçek klavye/fare tuşları iki kopyaya da gidiyordu (test sırasında Esc/mola açılıyordu) → testte gerçek cihazlar kapatılıyor.

## Tam döngü testi (`tools\run-2p-test.ps1`, varsayılan `-Scenario full`)
Host+istemci birlikte, her adım iki tarafta `ADIM/OK/FAIL` logu (`tools\logs\play_host.log`, `play_client.log`):
1. İstemci hazır → host Vardiya Çanı → gece. (test: düşman/otomatik arıza kapalı, yakıt %60)
2. **İki kişilik varil** (test için kulübe önüne doğuruluyor): `VARİL iki kişiyle kalktı`, `İKİ KİŞİLİK TAŞIMA 5,2 m` (iki tarafta)
3. **İstemci bidon → fener → dök**: `YAKIT döküldü: 48,0 → 59,7`
4. **Host değerli eşya → teslim sandığı**: `TESLİM: kazanç 0 → 46`
5. Ağaç çarpışma testi (yukarıda)
6. **Host boru arızası çıkarır, istemci tamir eder**: `BORU TAMİR edildi`
7. Host kuleye tırmanır, istemciyi test kancasıyla bayıltır (`KnockOutServer`) → **istemci hayalet**, uçarak balkon kapısından lamba odasına girer → **host Ruh Çanı'nı çalar** → `DİRİLTME: istemci dirildi`
8. `-autotest-fastnight` (NightManager.DebugSetElapsedServer) → **şafak → sonuç ekranı** (`VARDİYA RAPORU — 1. GECE / İHTAR`) → host devam → **kulübe** (`KULÜBE: gece 2`)
9. Host çıkar → istemci ana menüye döner, BİLDİRİ notu "Host oyunu kapattı" (play_client_13_after_host_left)
Ekran görüntüleri: `tools\screens\play_host_*.png`, `play_client_*.png` (ghost_view, ghost_in_lamp_room, revived, results, hub_after_night dahil).

### Diğer senaryolar
- `-Relay`: host `-autohostrelay` (davet kodu loga `JOINCODE=` ve `%TEMP%\fener_joincode.txt`), istemci `-autojoincode`. **Tam döngü Relay üzerinden de OK** (kod örn. `FL9K8M`). Loglar `tools\logs\relay_host.log`, `relay_client.log`.
- `-Scenario disconnect`: istemci gece ortasında LeaveToMenu → host etkilenmedi (`evre Night … yeni hata 0`). `-KillClientAfterSec 12` (süreç öldürme): host ~30 sn sonra (transport zaman aşımı) oyuncuyu düşürdü, gece devam, hata 0.
- `-Scenario latejoin`: gece ortası katılan feneri aldı.
- Editör: `PlaytestRunner.RunIsland` OK; `RunMainMenu` OK (bir koşuda botun merdivende takılması → tekrarında OK; bot yön bulma kararsızlığı).

## Son koşu (final build, BuildEverythingBatch sonrası)
Host ve istemci: `SONUÇ: OK — başarısız adım 0, hata/istisna 0`; teslim `kazanç 0 → 144`, varil 5.3 m, tamir, hayalet→diriltme, sonuç, kulübe, host çıkınca menü. Player.log'larda istisna/hata/NetworkVariable uyarısı yok.

## Kalanlar (cilalama ajanına)
- KOTA TAMAM damgası fişin sağ kenarından taşıyor (kozmetik).
- Kopan istemci (süreç ölümü) ~30 sn sunucuda kalıyor (UnityTransport DisconnectTimeout varsayılan); 10 sn'ye indirilebilir.
- Botun fener merdiveninde ara sıra ~4.5 m'de takılması: gerçek oyuncuda iç kenarda küçük bir takılma noktası olabilir — canlı testte bakılmalı.
- Teslim sandığına bırakırken eşya sandığın önünde tutuluyor (tutma noktası engel raycast'iyle sandığın önüne çekiliyor); oyuncu üstüne bakarak bırakmalı ya da atmalı — ipucu metni yeterli mi canlı testte bakılmalı.
- Cilalama listesindeki: gece geniş planı karanlık, HUD kalabalık (toast'lar zaten en fazla 2), kulübe içi gün batımı kırmızımsı.
- İngilizce dil (manager planında).
