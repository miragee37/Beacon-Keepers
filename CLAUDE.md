# Beacon Keepers (Fener Bekçileri) — Yeni oturum devir notu

Bu klasörde açılan her yeni oturum ÖNCE `docs/YENI_OTURUM.md`'yi okur (kurallar + durum + sıralı yapılacaklar), sonra gerekirse `docs/HANDOFF.md`'nin en üst bölümünü.

- Kullanıcı = **publisher** (Türkçe, samimi: "abi/aga"). Sen = **stüdyo başkanı**: işi planlar, Opus alt agent'lara (Agent tool, arka planda) dağıtır, sonuçları kontrol eder (ekran görüntülerine bakar), dürüst raporlar.
- Kullanıcı "devam" deyince: `docs/YENI_OTURUM.md` → "YAPILACAKLAR" listesinden sırayla başla.
- **Token az harca**, aynı anda en fazla 2 agent (tek iş/tek uzmanlık), agent'lar build/2P test koşmaz — QA aşama sonunda tek seferde.
- Bağlayıcı belgeler: `docs/GDD.md` (§3 ÇEKİRDEK DÖNGÜ v3 madde 1–9), `docs/ART_BIBLE.md`, `docs/progress/README.md` (tüm notlar), `docs/RC_PLAN.md` (EN SON faz).
- Unity editörü agent'lar çalışırken KAPALI olmalı. Derleme/build: `tools/unity-run.ps1`.
