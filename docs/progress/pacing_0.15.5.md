# Tempo / altın ayar — v0.15.5 (2026-12-04)

Publisher: "Görevler çok yavaş, boş boş dolaşıyoruz." Hedef (GDD §3 v3: ~%50 av/keşif, ~%20 kriz, "ara sıra kriz, sürekli angarya değil"):
ilk iş ≤30–40 sn, iki iş arası ort. ~40–60 sn, en uzun ~90 sn, aynı anda ≤3 kriz, gece ilerledikçe hafif hızlanma.

## Kök neden (v0.15 Olay Yönetmeni)
1. **Telgraf BÜYÜK talepti**: tek büyük slotu telgrafın bütün ömrü boyunca (100–280 sn, ≤320) tuttu → telgraf sürerken kaya/sis/fırtına/SOS
   gelemedi, telgraflar da birbirini bekledi; bitince 45–90 sn sakin pencere. Büyük slot döngüsü ≈ 200 + 75 sn.
2. **Tek KÜÇÜK slot** arızalar + bütün kurulum uyarıları (yağ, yay, halat, jeneratör, boru) için ortak; arıza onarılana dek slotu tuttu,
   kurulum uyarısı (yağ/yay) doldurulana dek ≤180 sn tuttu; her bitişte yine 45–90 sn sakin pencere. `maxSimultaneousBreakdowns 2` fiilen 1 oldu.
3. Üstüne global `startGap` 20 sn + `crossGap` 20 sn; ilk arıza 45–65 sn, ilk telgraf 35–55 sn + plan adımı jitter'ı (~+40 sn).
Sonuç (2P G1): iş sayısı 21 → 17, ort. boşluk 52 → 65 sn, en uzun 109 → 134 sn; G3/G5'te arıza sayısı 20–27 → 2.5–3 (kurulum uyarıları küçük slotu yedi).

Not: git'te yönetmensiz sürüm yok (ilk commit 4ad5e28 yönetmeni içeriyor) → "v0.14 (önce)" sütunu yönetmen kapalı (Bypass) davranışın modelidir.

## Zamanlama parametreleri (önce → sonra)
| Kaynak / kural | v0.15 | v0.15.5 |
|---|---|---|
| Büyük sonrası sakin pencere | 45–90 (solo 90 → 4P 45, ±10) her iki türe | yalnız BÜYÜK→BÜYÜK: 20–60 (solo 50 → 4P 30, ±6) |
| Küçük sonrası ara | 45–90 (sakin pencere) | solo 15 → 4P 6 sn |
| crossGap / startGap | 20 / 20 | 6 / 6 |
| Küçük slot sayısı | 1 | 2 (1–2P), 3 (3–4P); büyük olay sürerken de açık |
| Toplam yığılma sınırı | (1+1) | `tempoMaxConcurrent` 3 |
| Kurulum uyarısı slot tutma | ≤180–240 sn | ≤45 sn (iş sürer, slot boşalır) |
| Telgraf | BÜYÜK, 2–4 (+1 3P+) ×1.5, ilk 35–55 + adım jitter | KÜÇÜK, 3–5 (+1 3P, +2 4P) ×1.5 (tür başına 1 → en çok 6), ilk 15–27 sn |
| Arıza aralığı | 60–120 × (1−0.1·gece) | 50–95 × (1−0.1·gece) × oyuncu {1.1,1,0.85,0.75} × gece içi 1→0.85 |
| İlk arıza | 45–65 sn | 25–37 sn |
| Aynı anda arıza | 2 | 2 (3–4P: 3) |
| Değişmedi | final sessizliği (posta geçişinden 120 sn önce → pencere sonu; G5 ara gemiler 45), Scenario/HoldBig (M6), SOS (M5), kaya (G2 %30), sis dalgası (G2 %55), fırtına tepeleri (G3), Suppress (Playground), şafağa 30 sn kala yok, maxWait'ler | |

Hepsi `GameBalance` "[TEMPO 0.15.5] Olay yönetmeni" başlığında + `GameBalance.asset`'te (EventDirector'ın eski serileştirilmiş sakin pencere alanları kaldırıldı).

## Önce / sonra (model, 200 gece/hücre)
Model: `tools/tempo-sim.cs` (oyundan bağımsız C# simülasyonu; PowerShell `Add-Type` ile koşar). "İş" = telgraf, arıza, kurulum uyarısı,
büyük olay (kaya, sis dalgası, fırtına tepesi, SOS, final perdesi), bonus gemi, posta gemisi uyarısı. Varsayımlar: onarım 25–55 sn (2P),
telgraf %80 süre içinde (%35–90'da) biter; kurulumlar G2 jeneratör, G3 +boru, G4–5 +yağlayıcı (G5 ×1.7); Martı Ganimeti ve anlık
tehlikeler (şimşek/dev dalga) sayılmadı. "En uzun (final dışı)" = posta gemisi final sessizliğine değmeyen en uzun boşluk.

| Gece × oyuncu | ilk iş (sn) önce→v0.15→sonra | iş/gece | ort. boşluk (sn) | en uzun, final dışı (sn) | en uzun, tümü (sn) |
|---|---|---|---|---|---|
| G1 2P | 54 → 54 → **21** | 21 → 17 → **24** | 52 → 65 → **46** | 106 → 123 → **91** | 109 → 134 → 105 |
| G1 4P | 54 → 54 → **21** | 22 → 20 → **31** | 49 → 54 → **37** | 103 → 102 → **65** | 108 → 113 → 97 |
| G3 2P | 54 → 54 → **21** | 38 → 22 → **43** | 37 → 65 → **33** | 87 → 135 → **72** | 89 → 140 → 114 |
| G3 4P | 53 → 53 → **21** | 39 → 26 → **53** | 36 → 55 → **27** | 86 → 110 → **60** | 88 → 119 → 105 |
| G5 2P | 54 → 54 → **21** | 42 → 21 → **42** | 33 → 65 → **34** | 68 → 136 → **71** | 69 → 138 → 99 |
| G5 4P | 53 → 53 → **21** | 43 → 25 → **59** | 32 → 55 → **24** | 68 → 114 → **59** | 69 → 115 → 96 |
(G1 1P: ort 50, final dışı en uzun 96. G2 2P: 30 iş, ort 38. "Tümü" sütunundaki ~100–115 sn posta gemisi final sessizliği — bilinçli, gemi geçişi kendisi iştir.)

Yönetmen işleri aynı anda ≤3 (kural). Bonus gemi/posta gemisi yönetmen dışı → toplam görünür iş 4P'de anlık 4–5'e çıkabilir.

## Otomatik test kancası
Host log'u: her yönetmen işi + bonus gemi + posta gemisi uyarısında `[FENER] TEMPO: t=<gece sn> olay=<tür> (aktif N)`;
gece sonunda `[FENER] TEMPO ÖZET: iş X, ilk t=…, ort boşluk … sn, en uzun … sn` (`EventDirector.LogTempo`).

## Riskler / doğrulanmadı
- Model tahmini; gerçek his 2P QA'da TEMPO ÖZET satırlarıyla doğrulanmalı. 4P G3–G5 yoğun (ort. 24–27 sn) — kalabalıkta "boğulma" olursa
  önce `breakdownPlayerIntervalScale[3]` 0.75 → 0.85.
- Telgraf artık küçük: büyük olayla aynı anda gelebilir (istenen); 1–2P'de telgraf + arıza iki küçük slotu doldurunca kurulum uyarıları sırada bekler (≤maxWait).
- Kurulum uyarısı slotu 45 sn sonra bırakır: yağ/yay doldurulmamışsa ikinci bir uyarı yığılmaz (sistemler tek uyarı verir), sorun yok.
- `RunningSmall` artık ilk küçük işi döner (dış kullanıcı yok).
