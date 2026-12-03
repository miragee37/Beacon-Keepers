// Arayüzün çalışma anında ihtiyaç duyduğu sprite'lar (alet/şapka/yükseltme ikonları vb.). UIBuilder doldurur; elle de değiştirilebilir.
using Fener.Gameplay;
using Fener.Items;
using UnityEngine;

namespace Fener.UI
{
    [CreateAssetMenu(menuName = "Fener/UI Skin", fileName = "UISkin")]
    public class UISkin : ScriptableObject
    {
        public static UISkin Current;

        [Header("Aletler")]
        [Tooltip("El feneri ikonu")] public Sprite lantern;
        [Tooltip("İşaret fişeği ikonu")] public Sprite flare;
        [Tooltip("İngiliz anahtarı ikonu")] public Sprite wrench;
        [Tooltip("[M3] Kazma / balta ikonları")] public Sprite pickaxe, axe;
        [Tooltip("[v0.13] Balık şiş ikonları (Raw, Cooked, Burnt)")] public Sprite[] skewerFish = new Sprite[3];
        [Tooltip("[v0.13] Sucuk şiş ikonları (Raw, Cooked, Burnt)")] public Sprite[] skewerSucuk = new Sprite[3];
        [Header("Kozmetik")]
        [Tooltip("Şapka ikonları (Kasket, Bere, Kovboy, Korsan, Tavşan Kulağı, Trafik Konisi, Kaptan, Silindir)")] public Sprite[] hats = new Sprite[8];
        [Tooltip("Bekçi portresi")] public Sprite keeper;
        [Header("Dükkân")]
        [Tooltip("Yükseltme ikonları (UpgradeType sırasıyla)")] public Sprite[] upgrades = new Sprite[6];
        [Tooltip("[M2 UI] Kurulum kiti ikonları (el çizimi)")] public Sprite kitPipeline;
        public Sprite kitCatapult;
        [Tooltip("[M3 UI] Vinç, zipline/sapan, yağlayıcı, otomatik düdük, martı düdüğü")] public Sprite kitCrane, kitZipline, kitOiler, kitAutoHorn, kitGullHorn;
        [Tooltip("[M4 UI] Jeneratör + lamba hattı, fişek rampası, araba rayı, yokuş kızağı")] public Sprite kitGenerator, kitFlareRamp, kitRail, kitSled;
        [Header("Tuşlar")]
        public Sprite keycap;
        public Sprite mouseLeft;
        public Sprite mouseRight;

        public Sprite ToolIcon(ToolType t)
        {
            switch (t)
            {
                case ToolType.Lantern: return lantern;
                case ToolType.Flare: return flare;
                case ToolType.Wrench: return wrench;
                case ToolType.Pickaxe: return pickaxe;
                case ToolType.Axe: return axe;
            }
            return null;
        }

        /// <summary>Alet ikonu; şişte türe ve pişme hâline göre.</summary>
        public Sprite ToolIcon(ToolItem t)
        {
            if (t == null) return null;
            if (t is Skewer sk)
            {
                var arr = sk.IsSucuk ? skewerSucuk : skewerFish;
                int i = (int)sk.State;
                if (arr == null || arr.Length == 0) return null;
                var sp = arr[Mathf.Clamp(i, 0, arr.Length - 1)];
                return sp != null ? sp : (arr[0] != null ? arr[0] : null);
            }
            return ToolIcon(t.Type);
        }

        public Sprite Hat(int i) => hats != null && i >= 0 && i < hats.Length ? hats[i] : null;
        public Sprite Kit(string id)
        {
            switch (id)
            {
                case StationCatalog.Pipeline: return kitPipeline;
                case StationCatalog.Catapult: return kitCatapult;
                case StationCatalog.Crane: return kitCrane;
                case StationCatalog.Zipline: return kitZipline;
                case StationCatalog.Oiler: return kitOiler;
                case StationCatalog.AutoHorn: return kitAutoHorn;
                case StationCatalog.GullHorn: return kitGullHorn;
                case StationCatalog.Generator: return kitGenerator; // [M4 UI]
                case StationCatalog.FlareRamp: return kitFlareRamp;
                case StationCatalog.Rail: return kitRail;
                case StationCatalog.Sled: return kitSled;
            }
            return null;
        }
        public Sprite Upgrade(UpgradeType u) => upgrades != null && (int)u < upgrades.Length ? upgrades[(int)u] : null;
    }
}
