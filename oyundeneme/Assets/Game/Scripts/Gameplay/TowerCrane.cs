// [M3] KULE VİNCİ (GDD İstasyon Kurulum Noktaları 2): batı uçurumu ↔ batı kumsalı. "crane" Installation (direk → bom → tambur).
// Tamamken: kumsaldaki platformda sepete eşya/varil/oyuncu konur, zil [E] çalınır (yukarıda çalar + yakındakilere bildirim);
// tepede tamburun SAĞ yarısı [E basılı tut] = sar (1 kişi 0.85 m/sn, 2 kişi 1.7 m/sn), SOL yarısı [E basılı tut] = sal (2.2 m/sn).
// Kimse tutmazsa: tepede mandal tutar; yolun ortasında sepet yavaşça geri kayar (0.45 m/sn). Halat boyu = sunucu NetworkVariable
// (geç katılan doğru görür); her eşte kanca/halat/tambur aynı formülle konumlanır. Sepetteki eşyaları SUNUCU, oyuncuyu SAHİBİ sepetle taşır.
// [OLAY YÖNETMENİ] yıpranma EventDirector'a KÜÇÜK talep (izin gelene dek halat sağlam); DebugSetFrayServer yönetmeni atlar.
// GDD madde 7: sarma süresi biriktikçe halat YIPRANIR (uyarılı, kırmızımsı halat + gıcırtı); yıpranmışken ~22 sn daha sarılırsa KOPAR
// (sepet düşer, tambur kilitli). İngiliz anahtarı elde, tambura [E basılı tut] 3.5 sn → onarılır.
using System.Collections.Generic;
using Fener.Audio;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    [DefaultExecutionOrder(-40)]
    public class TowerCrane : NetworkBehaviour
    {
        public static TowerCrane Instance { get; private set; }

        public enum Fray : byte { Ok = 0, Frayed = 1, Snapped = 2 }

        [SerializeField] Installation installation;
        [SerializeField] Transform rope, hook, drum, pulley, bell, topPoint;
        [Tooltip("Kurulum tamamken açılan kontrol tetikleri")] [SerializeField] Collider[] controlColliders;
        [SerializeField] float raiseSpeed = 0.85f, lowerSpeed = 2.2f, slipSpeed = 0.45f, snapSpeed = 7f;
        [Tooltip("Yıpranmadan önce toplam sarma süresi (sn) aralığı")] [SerializeField] Vector2 wearLimit = new Vector2(80f, 150f);
        [Tooltip("Yıpranmışken bu kadar sn daha sarılırsa kopar")] [SerializeField] float frayToSnap = 22f;

        readonly NetworkVariable<float> m_Rope = new NetworkVariable<float>(10f);
        readonly NetworkVariable<byte> m_Raisers = new NetworkVariable<byte>(0);
        readonly NetworkVariable<byte> m_Lowerers = new NetworkVariable<byte>(0);
        readonly NetworkVariable<byte> m_Fray = new NetworkVariable<byte>(0);

        readonly HashSet<ulong> m_Raise = new HashSet<ulong>(), m_Lower = new HashSet<ulong>();
        readonly List<ulong> m_Tmp = new List<ulong>();
        float m_ServerRope = -1f, m_Shown = -1f, m_Speed, m_DrumAngle, m_SyncT, m_Wear, m_FrayWear, m_WearLimit = 110f, m_BellCd, m_CreakT;
        bool m_WasAtTop = true, m_Inited;
        Quaternion m_DrumBase = Quaternion.identity, m_PulleyBase = Quaternion.identity;
        Renderer[] m_RopeRends;
        MaterialPropertyBlock m_Mpb;
        SoundHandle m_Loop;
        bool m_CollidersOn = true;

        public static float RopeMin => StationAnchors.CraneRopeMin;
        public static float RopeMax => StationAnchors.CraneRopeMax;
        public bool IsComplete => installation != null && installation.IsComplete;
        public float RopeLength => IsSpawned ? m_Rope.Value : RopeMax;
        public float ShownRope => m_Shown < 0f ? RopeLength : m_Shown;
        public bool IsAtTop => RopeLength <= RopeMin + 0.05f;
        public bool IsAtBottom => RopeLength >= RopeMax - 0.05f;
        public Fray RopeState => (Fray)(IsSpawned ? m_Fray.Value : 0);
        public int Raisers => m_Raisers.Value;
        public int Lowerers => m_Lowerers.Value;
        public Vector3 DrumPos => drum != null ? drum.position : transform.position;
        public Vector3 BellPos => bell != null ? bell.position : transform.position;
        public Vector3 BasketPos => BasketBase(ShownRope);

        void Awake() { Instance = this; }
        public override void OnDestroy() { if (Instance == this) Instance = null; StopLoop(); base.OnDestroy(); }

        void Init()
        {
            if (m_Inited) return;
            m_Inited = true;
            if (drum != null) m_DrumBase = drum.localRotation;
            if (pulley != null) m_PulleyBase = pulley.localRotation;
            m_RopeRends = rope != null ? rope.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            m_Mpb = new MaterialPropertyBlock();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            Init();
            if (IsServer)
            {
                m_ServerRope = RopeMax; m_Rope.Value = RopeMax;
                m_WearLimit = Random.Range(wearLimit.x, wearLimit.y);
                NightManager.OnRunResetServer += HandleReset;
            }
            m_Shown = m_Rope.Value;
            Apply(m_Shown);
        }

        public override void OnNetworkDespawn() { NightManager.OnRunResetServer -= HandleReset; StopLoop(); }

        void HandleReset()
        {
            m_Raise.Clear(); m_Lower.Clear(); m_Raisers.Value = 0; m_Lowerers.Value = 0;
            m_ServerRope = RopeMax; m_Rope.Value = RopeMax;
            m_Fray.Value = 0; m_Wear = 0f; m_FrayWear = 0f;
        }

        // ---------------------------------------------------------------- kontrol (SUNUCU)
        public void HoldServer(ulong id, bool raise, bool on)
        {
            if (!IsServer) return;
            var set = raise ? m_Raise : m_Lower;
            if (on && IsComplete && RopeState != Fray.Snapped) set.Add(id); else { m_Raise.Remove(id); m_Lower.Remove(id); }
            m_Raisers.Value = (byte)m_Raise.Count; m_Lowerers.Value = (byte)m_Lower.Count;
        }

        public void RingBellServer(ulong by)
        {
            if (!IsServer || !IsComplete || m_BellCd > 0f) return;
            m_BellCd = 1.5f;
            var p = PlayerController.Get(by);
            BellRpc(p != null ? p.Nickname : "");
        }

        [Rpc(SendTo.ClientsAndHost)]
        void BellRpc(string nick)
        {
            Sfx.Play("crane_bell", BellPos);
            if (topPoint != null) Sfx.Play("crane_bell", topPoint.position, 0.75f);
            var me = PlayerController.Local;
            if (me == null || topPoint == null) return;
            if (Vector3.Distance(me.transform.position, topPoint.position) < 28f && Vector3.Distance(me.transform.position, BellPos) > 8f)
                GameplayEvents.RaiseToast(Loc.F("crane.bellToast", string.IsNullOrEmpty(nick) ? Loc.T("toast.someone") : nick), ToastKind.Info);
        }

        /// <summary>SUNUCU: halatı onar (yıpranmış / kopuk).</summary>
        public void RepairServer(ulong by)
        {
            if (!IsServer || RopeState == Fray.Ok) return;
            m_Fray.Value = 0; m_Wear = 0f; m_FrayWear = 0f;
            m_WearLimit = Random.Range(wearLimit.x, wearLimit.y);
            Sfx.PlayNet("wrench_tighten", DrumPos);
            var nm = NightManager.Instance;
            if (nm != null) { nm.BroadcastToast(Loc.Pack("crane.repaired"), ToastKind.Good); nm.RecordRepairServer(by); }
            Debug.Log("[FENER] Vinç: halat onarıldı");
        }

        /// <summary>SUNUCU (test): halat durumunu zorla.</summary>
        public void DebugSetFrayServer(Fray f) { if (IsServer) { m_Fray.Value = (byte)f; if (f == Fray.Snapped) { m_Raise.Clear(); m_Lower.Clear(); } } }
        /// <summary>SUNUCU (test): halat boyunu ayarla.</summary>
        public void DebugSetRopeServer(float len) { if (IsServer) { m_ServerRope = Mathf.Clamp(len, RopeMin, RopeMax); m_Rope.Value = m_ServerRope; } }

        void ServerTick(float dt)
        {
            var nm = NightManager.Instance;
            if (m_BellCd > 0f) m_BellCd -= dt;
            // geçersiz tutanları ayıkla
            if (m_Raise.Count + m_Lower.Count > 0)
            {
                m_Tmp.Clear();
                foreach (var id in m_Raise) if (BadHolder(id)) m_Tmp.Add(id);
                foreach (var id in m_Lower) if (BadHolder(id)) m_Tmp.Add(id);
                if (m_Tmp.Count > 0) { foreach (var id in m_Tmp) { m_Raise.Remove(id); m_Lower.Remove(id); } m_Raisers.Value = (byte)m_Raise.Count; m_Lowerers.Value = (byte)m_Lower.Count; }
            }
            float r = m_ServerRope < 0f ? RopeMax : m_ServerRope;
            bool complete = IsComplete;
            bool raising = false;
            if (!complete) { r = RopeMax; if (m_Raise.Count + m_Lower.Count > 0) { m_Raise.Clear(); m_Lower.Clear(); m_Raisers.Value = 0; m_Lowerers.Value = 0; } }
            else if (RopeState == Fray.Snapped) r = Mathf.MoveTowards(r, RopeMax, snapSpeed * dt);
            else
            {
                float v = 0f;
                if (m_Raise.Count > 0) v -= raiseSpeed * Mathf.Min(2, m_Raise.Count) * (m_Raise.Count > 2 ? 1.15f : 1f);
                if (m_Lower.Count > 0) v += lowerSpeed;
                if (m_Raise.Count == 0 && m_Lower.Count == 0 && r > RopeMin + 0.03f && r < RopeMax) v = slipSpeed; // mandal yalnız tepede tutar
                float nr = Mathf.Clamp(r + v * dt, RopeMin, RopeMax);
                raising = nr < r - 1e-5f && m_Raise.Count > 0;
                r = nr;
            }
            bool atTop = r <= RopeMin + 0.03f;
            if (atTop && !m_WasAtTop) Sfx.PlayNet(Sfx.ImpactWood, DrumPos); // mandal "klak"
            m_WasAtTop = atTop;

            // aşınma → yıpranma → kopma (yalnız gece; uyarılı)
            if (raising)
            {
                m_Wear += dt * FinaleDirector.FaultRate; // [M6] Büyük Final: halat daha çabuk yıpranır
                bool night = nm != null && nm.IsNight;
                if (RopeState == Fray.Ok && night && m_Wear >= m_WearLimit)
                {
                    // [OLAY YÖNETMENİ] "halat yıprandı" = KÜÇÜK talep; izin gelene dek halat sağlam kalır (aşınma birikir)
                    if (m_FrayTicket == null || m_FrayTicket.IsFinished)
                        m_FrayTicket = EventDirector.Request(EventKind.InstallWarning, EventSize.Small, FrayServer,
                            () => RopeState != Fray.Ok && IsComplete, 300f, 0, null, false, 180f);
                }
                else if (RopeState == Fray.Frayed)
                {
                    m_FrayWear += dt;
                    if (m_FrayWear >= frayToSnap) SnapServer();
                }
            }

            m_ServerRope = r;
            m_SyncT -= dt;
            if (Mathf.Abs(r - m_Rope.Value) > 0.01f && (m_SyncT <= 0f || Mathf.Abs(r - m_Rope.Value) > 0.25f || atTop || r >= RopeMax)) { m_Rope.Value = r; m_SyncT = 0.05f; }
        }

        EventTicket m_FrayTicket;

        bool FrayServer()
        {
            if (RopeState != Fray.Ok || !IsComplete) return false;
            m_Fray.Value = (byte)Fray.Frayed; m_FrayWear = 0f;
            var nm = NightManager.Instance;
            if (nm != null) nm.BroadcastToast(Loc.Pack("crane.frayed"), ToastKind.Warning);
            Sfx.PlayNet("rope_creak", rope != null ? rope.position : DrumPos);
            Debug.Log("[FENER] Vinç: halat YIPRANDI (uyarı)");
            return true;
        }

        void SnapServer()
        {
            m_Fray.Value = (byte)Fray.Snapped;
            m_Raise.Clear(); m_Lower.Clear(); m_Raisers.Value = 0; m_Lowerers.Value = 0;
            Sfx.PlayNet("rope_snap", rope != null ? rope.position : DrumPos);
            var nm = NightManager.Instance;
            if (nm != null) nm.BroadcastToast(Loc.Pack("crane.snapped"), ToastKind.Danger);
            Debug.Log("[FENER] Vinç: halat KOPTU");
        }

        bool BadHolder(ulong id)
        {
            var p = PlayerController.Get(id);
            return p == null || p.IsGhost || (p.Ragdoll != null && p.Ragdoll.IsDown) || Vector3.Distance(p.transform.position, DrumPos) > 4.5f;
        }

        // ---------------------------------------------------------------- konum (herkeste)
        Vector3 BasketBase(float len)
        {
            var par = hook != null && hook.parent != null ? hook.parent : transform;
            return par.TransformPoint(StationAnchors.CraneRopeTopLocal + Vector3.down * (len + StationAnchors.CraneHookToBasket));
        }

        bool InBasket(Vector3 p, Vector3 basketBase)
        {
            var par = hook != null && hook.parent != null ? hook.parent : transform;
            Vector3 l = Quaternion.Inverse(par.rotation) * (p - basketBase);
            return Mathf.Abs(l.x) < 0.68f && Mathf.Abs(l.z) < 0.68f && l.y > -0.2f && l.y < 2.2f;
        }

        void Apply(float len)
        {
            if (hook != null) hook.localPosition = StationAnchors.CraneRopeTopLocal + Vector3.down * len;
            if (rope != null) { var s = rope.localScale; s.y = Mathf.Max(0.05f, len); rope.localScale = s; }
        }

        void FixedUpdate()
        {
            if (!IsSpawned) return;
            Init();
            float dt = Time.fixedDeltaTime;
            if (IsServer) ServerTick(dt);
            float target = IsServer ? m_ServerRope : m_Rope.Value;
            if (target < 0f) target = RopeMax;
            float prev = m_Shown < 0f ? target : m_Shown;
            float next = IsServer ? target : Mathf.MoveTowards(prev, target, Mathf.Max(2.6f, Mathf.Abs(target - prev) * 6f) * dt);
            Vector3 oldB = BasketBase(prev);
            Apply(next);
            m_Shown = next;
            Vector3 delta = BasketBase(next) - oldB;
            m_Speed = (prev - next) / dt; // + = yükseliyor
            if (delta.sqrMagnitude < 1e-10f || RopeState == Fray.Snapped) return; // kopunca taşımaz: içindekiler kendi düşer
            // sepettekileri taşı: eşyalar sunucuda, yerel oyuncu sahibinde
            if (IsServer)
                foreach (var g in Grabbable.All)
                {
                    if (g == null || !g.IsSpawned || g.IsHeld || g.Body == null || g.Body.isKinematic) continue;
                    if (InBasket(g.Body.position, oldB)) g.Body.position += delta;
                }
            var me = PlayerController.Local;
            if (me != null && me.IsSpawned && !me.IsGhost && me.Body != null && !me.Body.isKinematic && InBasket(me.Body.position, oldB))
            {
                me.Body.position += delta;
                if (delta.y > 0f) { var v = me.Body.linearVelocity; if (v.y < 0f) { v.y = 0f; me.Body.linearVelocity = v; } }
            }
        }

        void Update()
        {
            if (!IsSpawned) return;
            Init();
            bool complete = IsComplete;
            // [0.15.1] gerçek collider durumuna bak: baştan kurulu gelince (Playground / sezon kaydı) da açılsın
            if (controlColliders != null) foreach (var c in controlColliders) if (c != null && c.enabled != complete) c.enabled = complete;
            // tambur + makara dönüşü
            float dt = Time.deltaTime;
            m_DrumAngle += m_Speed * dt / 0.3f * Mathf.Rad2Deg;
            if (drum != null) drum.localRotation = m_DrumBase * Quaternion.AngleAxis(m_DrumAngle, Vector3.right);
            if (pulley != null) pulley.localRotation = m_PulleyBase * Quaternion.AngleAxis(-m_DrumAngle * 1.6f, Vector3.right);
            // halat görünüşü: yıpranınca kırmızımsı, kopunca gizli
            var st = RopeState;
            if (complete && rope != null && rope.gameObject.activeSelf == (st == Fray.Snapped)) rope.gameObject.SetActive(st != Fray.Snapped);
            if (m_RopeRends != null && m_Mpb != null)
                foreach (var rr in m_RopeRends)
                {
                    if (rr == null) continue;
                    rr.GetPropertyBlock(m_Mpb);
                    Color c = st == Fray.Frayed ? Color.Lerp(new Color(0.75f, 0.35f, 0.25f), new Color(1f, 0.55f, 0.4f), 0.5f + 0.5f * Mathf.Sin(Time.time * 5f)) : Color.white;
                    m_Mpb.SetColor("_BaseColor", c); m_Mpb.SetColor("_Color", c);
                    rr.SetPropertyBlock(m_Mpb);
                }
            // sesler: hareket ederken tambur döngüsü; yıpranmışken ara sıra gıcırtı
            bool moving = complete && st != Fray.Snapped && Mathf.Abs(m_Speed) > 0.12f;
            if (moving)
            {
                if (!m_Loop.IsValid || !m_Loop.IsPlaying) m_Loop = AudioManager.PlayAttached("crane_winch", drum != null ? drum : transform, true, 0.9f);
                if (m_Loop.IsValid) AudioManager.SetHandlePitch(m_Loop, Mathf.Clamp(0.75f + Mathf.Abs(m_Speed) * 0.3f, 0.8f, 1.5f));
            }
            else StopLoop();
            if (st == Fray.Frayed && moving)
            {
                m_CreakT -= dt;
                if (m_CreakT <= 0f) { m_CreakT = Random.Range(3f, 6f); Sfx.Play("rope_creak", BasketBase(ShownRope) + Vector3.up * (StationAnchors.CraneHookToBasket + 2f), 0.8f); }
            }
        }

        void StopLoop() { if (m_Loop.IsValid) { m_Loop.Stop(0.2f); m_Loop = SoundHandle.None; } }
    }
}
