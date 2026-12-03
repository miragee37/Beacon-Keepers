// [M3] Sallanan el aleti temeli (Kazma, Balta): LMB → geriye kalkış + iniş; vuruş anında (iniş ortası) sahip istemci gözden kısa
// küre ışını atar (menzil ~2.4 m), isabeti sunucuya yollar. Sunucu: kaya düşmesi kayası → Rockfall; ağ nesnesi (yengeç/martı/eşya) →
// İngiliz anahtarı gibi itme; ağaç (Balta) → OnTreeHitServer. Kulübe rafına değil bodrum rafına konur (Cellar), rafta kinematik durur.
using Fener.Core;
using Fener.Gameplay;
using Fener.Player;
using UnityEngine;

namespace Fener.Items
{
    public abstract class SwingTool : ToolItem
    {
        public const byte ActSwing = 0, ActHit = 1, ActTree = 2;

        [Header("Sallama")]
        [Tooltip("Sallama süresi (sn)")] [SerializeField] protected float swingDuration = 0.5f;
        [Tooltip("İniş açısı (derece)")] [SerializeField] protected float swingAngle = 80f;
        [Tooltip("İki vuruş arası en kısa süre (sn)")] [SerializeField] protected float cooldown = 0.65f;
        [Tooltip("Vuruş menzili (m, gözden)")] [SerializeField] protected float range = 2.5f;
        [Tooltip("Vuruş noktası (sanat: StrikePoint)")] [SerializeField] protected Transform strikePoint;
        [Tooltip("Yengeç/martı/eşya itme kuvveti")] [SerializeField] protected float impulse = 6f;

        float m_SwingT = 1f;
        float m_LastUse = -10f;
        bool m_PendingImpact;
        PlayerController m_Owner;

        const float ImpactAt = 0.55f;

        public float Range => range;
        public Vector3 StrikePosition => strikePoint != null ? strikePoint.position : transform.position;
        /// <summary>Bu alet kaya kırar mı (Kazma: evet).</summary>
        public virtual bool BreaksRock => false;
        /// <summary>Son sahip vuruşunun sonucu (test): 0 yok, 1 ağ nesnesi/kaya, 2 ağaç, 3 statik yüzey.</summary>
        public int LastLocalImpact { get; private set; }

        protected override void LateUpdate()
        {
            if (m_SwingT < 1f)
            {
                m_SwingT = Mathf.Min(1f, m_SwingT + Time.deltaTime / Mathf.Max(0.05f, swingDuration));
                if (m_PendingImpact && m_SwingT >= ImpactAt) { m_PendingImpact = false; ImpactOwner(); }
            }
            base.LateUpdate();
        }

        /// <summary>Kalkış (0–0.4) → hızlı iniş (0.4–0.6) → dönüş.</summary>
        protected override void GetHeldPose(Transform anchor, PlayerController holder, bool onBelt, out Vector3 pos, out Quaternion rot)
        {
            base.GetHeldPose(anchor, holder, onBelt, out pos, out rot);
            if (onBelt || m_SwingT >= 1f) return;
            float t = m_SwingT, a;
            if (t < 0.4f) a = -45f * Mathf.SmoothStep(0f, 1f, t / 0.4f);
            else if (t < 0.6f) a = Mathf.Lerp(-45f, swingAngle, Mathf.SmoothStep(0f, 1f, (t - 0.4f) / 0.2f));
            else a = Mathf.Lerp(swingAngle, 0f, Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 0.4f));
            rot = Quaternion.AngleAxis(a, anchor.right) * rot;
            pos += anchor.forward * 0.12f * Mathf.Clamp01(a / Mathf.Max(1f, swingAngle)) + anchor.up * 0.05f * Mathf.Clamp01(-a / 45f);
        }

        protected override void OnUsePrimaryOwner(PlayerController owner)
        {
            if (Time.time - m_LastUse < cooldown) return;
            m_LastUse = Time.time;
            m_SwingT = 0f;
            m_PendingImpact = true;
            m_Owner = owner;
            SendUse(ActSwing, owner.transform.position, owner.transform.forward);
        }

        static readonly RaycastHit[] s_RockHits = new RaycastHit[16];

        void ImpactOwner()
        {
            var owner = m_Owner;
            if (owner == null || !owner.IsOwner || !IsHeld || HolderClientId != owner.OwnerClientId) return;
            var look = owner.Look;
            Vector3 origin = look != null ? look.LookOrigin : owner.transform.position + Vector3.up * 1.5f;
            Vector3 dir = look != null ? look.LookDirection : owner.transform.forward;
            LastLocalImpact = 0;
            if (!owner.RaycastFromEyes(range, out RaycastHit hit, 0.2f)) return;
            var col = hit.collider;
            // [QA 0.15] önde tabela/tetik (ör. kurulum tabelası) olsa da ışın üzerindeki kaya önceliklidir
            if (col.GetComponentInParent<Rockfall>() == null && Rockfall.Instance != null)
            {
                int n = Physics.RaycastNonAlloc(origin, dir, s_RockHits, range + 0.5f, Layers.InteractMask, QueryTriggerInteraction.Ignore);
                float bestD = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    var h = s_RockHits[i];
                    if (h.collider == null || h.distance >= bestD || h.collider.GetComponentInParent<Rockfall>() == null) continue;
                    bestD = h.distance; hit = h; col = h.collider;
                }
            }
            if (col.GetComponentInParent<Rockfall>() != null ||col.GetComponentInParent<Unity.Netcode.NetworkObject>() != null)
            {
                LastLocalImpact = 1;
                SendUse(ActHit, origin, dir, col.gameObject, hit.point);
                if (look != null) look.AddShake(0.22f);
                return;
            }
            if (OnStaticImpactOwner(owner, hit, origin, dir)) return;
            LastLocalImpact = 3;
            if (look != null) look.AddShake(0.12f);
        }

        /// <summary>SAHİP: ağ nesnesi olmayan yüzeye vuruş. true = işlendi (Balta: ağaç).</summary>
        protected virtual bool OnStaticImpactOwner(PlayerController owner, RaycastHit hit, Vector3 origin, Vector3 dir) => false;

        protected void MarkTreeImpact() { LastLocalImpact = 2; }

        protected override void OnUseServer(PlayerController holder, byte action, Vector3 origin, Vector3 direction, GameObject target, Vector3 point)
        {
            if (action == ActSwing) { BroadcastUseFx(ActSwing); return; }
            Vector3 eye = holder.transform.position + Vector3.up * 1.5f;
            if (Vector3.Distance(eye, point) > range + 2.5f) return;
            if (action == ActTree) { OnTreeHitServer(holder, point); return; }
            // kaya düşmesi
            var rf = Rockfall.Instance;
            if (rf != null && rf.TryHitServer(point, holder, BreaksRock)) return;
            // [M4] kesilebilir ağaç (TreeFelling; yalnız balta keser)
            var tf = TreeFelling.Instance;
            if (tf != null && tf.TryHitServer(point, holder, Type == ToolType.Axe)) return;
            if (target == null) return;
            if (!HitResolver.InRange(holder.transform.position + Vector3.up * 1.2f, target, point, range)) return;
            var info = new HitInfo { point = point, direction = direction, force = impulse, attackerClientId = holder.OwnerClientId, kind = HitKind.Other };
            if (HitResolver.ApplyServer(target, info, 1.0f)) Sfx.PlayNet(Sfx.WrenchHit, point);
        }

        /// <summary>SUNUCU: ağaca vuruş (Balta geçersiz kılar).</summary>
        protected virtual void OnTreeHitServer(PlayerController holder, Vector3 point) { }

        protected override void OnUseFx(byte action) { if (action == ActSwing) m_SwingT = 0f; }

        // ---------------------------------------------------------------- bodrum rafı
        /// <summary>SUNUCU: rafa koyar; alınana kadar kinematik (rafta asılı durur).</summary>
        public void PlaceOnRackServer(Vector3 pos, Quaternion rot)
        {
            if (!IsServer) return;
            DropServer(pos, rot, Vector3.zero);
            if (m_Body != null) { m_Body.isKinematic = true; m_Body.linearVelocity = Vector3.zero; }
        }

        /// <summary>Test: sahip istemcide hemen vuruş (sallama animasyonu dahil).</summary>
        public void DebugSwingOwner(PlayerController owner) { m_LastUse = -10f; OnUsePrimaryOwner(owner); }
    }
}
