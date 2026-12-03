// [M2] İstasyon kurulumları (GDD "İSTASYON KURULUM NOKTALARI"): parça türleri + parça kataloğu (parça başı fiyat, ad anahtarları).
// Yeni kurulum (ör. mancınık) eklemek: StationPart'a tür ekle (sona!), StationCatalog.PartPrice'a fiyat, PrefabFactory'de parça prefab'ı
// (GameplayPrefabs.stationParts), StationSystems prefab'ında Installation + InstallPoint çocukları.
using Fener.Core;

namespace Fener.Gameplay
{
    /// <summary>Kurulum parçası türü (ağda byte olarak gider; yalnız SONA ekle).</summary>
    public enum StationPart : byte
    {
        None = 0,
        PipeShort = 1,     // kısa boru, 1 kişi
        PipeLong = 2,      // uzun boru, 2 kişi
        CatapultFrame = 3, // mancınık çerçevesi (mancınık agent'ı)
        CatapultArm = 4,
        CatchNet = 5,
        HornClockwork = 6, // [M3] otomatik düdük saat mekanizması, 1 kişi
        HornBellows = 7,   // [M3] otomatik düdük körüğü, 1 kişi
        GullHut = 8,       // [M3] martı düdüğü tünek kutusu, 1 kişi
        GullHorn = 9,      // [M3] martı düdüğü puarlı korna, 1 kişi
        OilerTank = 10,    // [M3] yağlayıcı haznesi, 1 kişi
        OilerPipe = 11,    // [M3] yağlayıcı damlatma borusu, 1 kişi
        CraneMast = 12,    // [M3] vinç direği, 2 kişi
        CraneBoom = 13,    // [M3] vinç bomu, 2 kişi
        CraneWinch = 14,   // [M3] vinç tamburu, 1 kişi (ağır)
        ZipPosts = 15,     // [M3] zipline direk demeti, 2 kişi
        ZipCable = 16,     // [M3] kablo makarası (+ makara arabası)
        SlingBand = 17,    // [M3] insan sapanı lastiği
        Generator = 18,    // [M4] jeneratör gövdesi, 2 kişi
        CableReel = 19,    // [M4] lamba hattı kablo makarası (bir kol = 4–5 direk)
        LampHead = 20,     // [M4] lamba başlıkları (bir kolun tüm direkleri)
        FlareRack = 21,    // [M4] fişek rampası rafı, 2 kişi
        FlareTubes = 22,   // [M4] fişek tüp demeti
        FlareCrate = 23,   // [M4] fişek sandığı
        RailSection = 24,  // [M4] ray parçası, 2 kişi
        BufferStop = 25,   // [M4] ray uç tamponu
        SledRunners = 26,  // [M4] yokuş kızağı (ayaklı kızak), 2 kişi
        GreaseBucket = 27, // [M4] gres kovası (kayma yolu)
    }

    public static class StationCatalog
    {
        public const string Pipeline = "pipeline";
        public const string Catapult = "catapult";
        public const string Oiler = "oiler";     // [M3] yağlayıcı (2 parça = 120)
        public const string Crane = "crane";     // [M3] kule vinci (120 + 100 + 90 = 310)
        public const string Zipline = "zipline"; // [M3] zipline + insan sapanı (80 + 70 + 50 = 200)
        public const string AutoHorn = "autohorn"; // [M3] otomatik sis düdüğü (110 + 90 = 200)
        public const string GullHorn = "gullhorn"; // [M3] martı düdüğü (60 + 50 = 110)
        public const string Generator = "generator"; // [M4] jeneratör + lamba hattı (220 + 3×35 + 3×25 = 400)
        public const string FlareRamp = "flareramp"; // [M4] fişek rampası (90 + 60 + 40 = 190)
        public const string Rail = "rail";           // [M4] araba rayı (5×50 + tampon 50 = 300)
        public const string Sled = "sled";           // [M4] yokuş kızağı (90 + 40 = 130)

        /// <summary>GDD ÇEKİRDEK DÖNGÜ v3 madde 2b (parça parça satın alma): parça başı fiyat (akçe).
        /// Boru hattı 3 kısa + 2 uzun = 350; mancınık 120 + 100 + 80 = 300.</summary>
        public static int PartPrice(StationPart p)
        {
            switch (p)
            {
                case StationPart.PipeShort: return 50;
                case StationPart.PipeLong: return 100;
                case StationPart.CatapultFrame: return 120;
                case StationPart.CatapultArm: return 100;
                case StationPart.CatchNet: return 80;
                case StationPart.OilerTank: return 60;
                case StationPart.OilerPipe: return 60;
                case StationPart.CraneMast: return 120;
                case StationPart.CraneBoom: return 100;
                case StationPart.CraneWinch: return 90;
                case StationPart.ZipPosts: return 80;
                case StationPart.ZipCable: return 70;
                case StationPart.SlingBand: return 50;
                case StationPart.HornClockwork: return 110;
                case StationPart.HornBellows: return 90;
                case StationPart.GullHut: return 60;
                case StationPart.GullHorn: return 50;
                case StationPart.Generator: return 220;
                case StationPart.CableReel: return 35;
                case StationPart.LampHead: return 25;
                case StationPart.FlareRack: return 90;
                case StationPart.FlareTubes: return 60;
                case StationPart.FlareCrate: return 40;
                case StationPart.RailSection: return 50;
                case StationPart.BufferStop: return 50;
                case StationPart.SledRunners: return 90;
                case StationPart.GreaseBucket: return 40;
                default: return 100;
            }
        }
        /// <summary>[M4 UI] Kurulumların sabit sırası (bit indeksi; ResultData.stationsBuiltMask). YALNIZ SONA EKLE (en çok 32).</summary>
        public static readonly string[] AllIds = { Pipeline, Catapult, Oiler, Crane, Zipline, AutoHorn, GullHorn, Generator, FlareRamp, Rail, Sled };

        /// <summary>[M4 UI] id listesi → bit maskesi (bilinmeyen id atlanır + uyarı).</summary>
        public static uint MaskOf(System.Collections.Generic.IEnumerable<string> ids)
        {
            uint m = 0;
            if (ids == null) return 0;
            foreach (var id in ids)
            {
                int i = System.Array.IndexOf(AllIds, id);
                if (i >= 0 && i < 32) m |= 1u << i;
                else if (!string.IsNullOrEmpty(id)) UnityEngine.Debug.LogWarning("[FENER] StationCatalog.AllIds'te olmayan kurulum: " + id);
            }
            return m;
        }

        /// <summary>[M4 UI] bit maskesi → id listesi (AllIds sırasıyla).</summary>
        public static System.Collections.Generic.List<string> IdsOf(uint mask)
        {
            var l = new System.Collections.Generic.List<string>();
            for (int i = 0; i < AllIds.Length && i < 32; i++) if ((mask & (1u << i)) != 0) l.Add(AllIds[i]);
            return l;
        }

        /// <summary>[DEMO VİTRİNİ] Demoda yalnız boru hattı + mancınık satın alınır; diğerleri dünyada tebeşir taslak + "Tam sürümde"
        /// tabelası, dükkânda resim + açıklama + TAM SÜRÜMDE damgası (StationManager.PartBlockOf sunucuda reddeder).</summary>
        public static bool DemoLocked(string id) => Demo.IsDemo && id != Pipeline && id != Catapult;

        /// <summary>Kurulumun yerelleştirme anahtarı (ad). "st.name.pipeline" vb.</summary>
        public static string NameKey(string id) => "st.name." + id;
        public static string Name(string id) => Loc.Has(NameKey(id)) ? Loc.T(NameKey(id)) : id;

        public static string PartKey(StationPart p) => "st.part." + (int)p;
        public static string PartName(StationPart p) => Loc.Has(PartKey(p)) ? Loc.T(PartKey(p)) : p.ToString();
    }
}
