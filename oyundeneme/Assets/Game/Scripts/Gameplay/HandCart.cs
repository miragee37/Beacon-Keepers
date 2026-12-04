// [LEFTOVERS] İki kollu YÜK ARABASI: iki sap ([E] tut/bırak), iki kişi sürünce tam hız, tek kişi yavaş. Kasaya eşya/bidon konur,
// iki arkadaş binebilir (koltuk). Sert çarpmada sarsılır, binenler düşer; çok sert çarpmada devrilir (içindekiler saçılır).
// Devrilince sap ipucu "[E] Doğrult". Haritadan düşer / zemine gömülür / sıkışırsa en yakın zemine ışınlanır (eşyalar da).
// SUNUCU fizik yetkilisi (NetworkRigidbody); itenlerin konumu sunucuda yay kuvvetine çevrilir.
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    [RequireComponent(typeof(Rigidbody))]
    public class HandCart : NetworkBehaviour
    {
        static readonly List<HandCart> s_All = new List<HandCart>();
        public static IReadOnlyList<HandCart> All => s_All;

        [Tooltip("Sap tutma noktaları (yerel; 0 sol, 1 sağ)")] [SerializeField] Transform[] grips = new Transform[2];
        [Tooltip("Koltuklar (başlangıçta kapalı; ağda doğunca kararlı kimlikle açılır)")] [SerializeField] SeatPoint[] seats;
        [Tooltip("Tek kişi en fazla hız (m/sn)")] [SerializeField] float soloMaxSpeed = 1.8f;
        [Tooltip("İki kişi en fazla hız (m/sn)")] [SerializeField] float duoMaxSpeed = 5.2f;
        [Tooltip("Sap yayı (1/sn²)")] [SerializeField] float gripSpring = 55f;
        [Tooltip("Sap sönümü")] [SerializeField] float gripDamper = 9f;
        [Tooltip("Binenleri düşüren çarpma (m/sn hız değişimi)")] [SerializeField] float bumpThreshold = 3f;
        [Tooltip("Devirme eşiği (m/sn hız değişimi, sabit engele)")] [SerializeField] float tipThreshold = 4.6f;

        readonly NetworkVariable<ulong> m_Pusher0 = new NetworkVariable<ulong>(ulong.MaxValue);
        readonly NetworkVariable<ulong> m_Pusher1 = new NetworkVariable<ulong>(ulong.MaxValue);
        readonly NetworkVariable<bool> m_Tipped = new NetworkVariable<bool>(false);
        Rigidbody m_Body;
        Collider[] m_Colliders;
        Vector3 m_LastGood; bool m_HasGood;
        float m_SafetyTimer, m_TipTimer, m_ItemSafety;
        readonly HashSet<Collider> m_Ignored = new HashSet<Collider>();

        public bool IsTipped => m_Tipped.Value;
        public int PusherCount => (m_Pusher0.Value != ulong.MaxValue ? 1 : 0) + (m_Pusher1.Value != ulong.MaxValue ? 1 : 0);
        public ulong PusherOf(int handle) => handle == 0 ? m_Pusher0.Value : m_Pusher1.Value;
        public Rigidbody Body => m_Body;
        public IReadOnlyList<SeatPoint> Seats => seats;

        void Awake()
        {
            m_Body = GetComponent<Rigidbody>();
            m_Colliders = GetComponentsInChildren<Collider>(true);
        }

        public override void OnNetworkSpawn()
        {
            if (!s_All.Contains(this)) s_All.Add(this);
            m_Body.centerOfMass = new Vector3(0f, 0.3f, 0.05f);
            if (seats != null)
                for (int i = 0; i < seats.Length; i++)
                    if (seats[i] != null) { seats[i].SetStableKey((long)NetworkObjectId * 8 + i); seats[i].gameObject.SetActive(true); }
            if (IsServer)
            {
                m_LastGood = transform.position; m_HasGood = true;
                // [v0.15.2] gömülme çözülürken araba bir karede fırlamasın
                m_Body.maxDepenetrationVelocity = 2.5f;
                m_Body.maxAngularVelocity = 9f;
                m_PrevVel = Vector3.zero; m_PrevAng = Vector3.zero; m_HasPrev = false;
            }
        }

        public override void OnNetworkDespawn() { s_All.Remove(this); }
        public override void OnDestroy() { s_All.Remove(this); base.OnDestroy(); }

        // ---------------------------------------------------------------- saplar (HandCartHandle çağırır, SUNUCU)
        public string HandlePrompt(int handle, PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost) return "";
            if (m_Tipped.Value) return Loc.T("cart.right");
            ulong me = viewer.OwnerClientId;
            if (PusherOf(handle) == me) return Loc.T("cart.release");
            if (PusherOf(handle) != ulong.MaxValue) return Loc.T("cart.taken");
            return Loc.T(PusherCount == 0 ? "cart.grabSolo" : "cart.grab");
        }

        public bool HandleCan(int handle, PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost || viewer.IsSeated) return false;
            if (m_Tipped.Value) return true;
            ulong p = PusherOf(handle);
            return p == ulong.MaxValue || p == viewer.OwnerClientId;
        }

        public void HandleInteractServer(int handle, ulong clientId)
        {
            if (!IsServer) return;
            var pc = PlayerController.Get(clientId);
            if (pc == null || !HandleCan(handle, pc)) return;
            if (m_Tipped.Value) { RightServer(); return; }
            var v = handle == 0 ? m_Pusher0 : m_Pusher1;
            if (v.Value == clientId) { v.Value = ulong.MaxValue; return; }
            // aynı kişi öbür sapı tutuyorsa bırakıp buna geçsin
            if (m_Pusher0.Value == clientId) m_Pusher0.Value = ulong.MaxValue;
            if (m_Pusher1.Value == clientId) m_Pusher1.Value = ulong.MaxValue;
            v.Value = clientId;
            if (pc.Carry != null && pc.Carry.IsCarrying) pc.Carry.ReleaseServer(Vector3.zero);
            Sfx.PlayNet(Sfx.Grab, grips[handle] != null ? grips[handle].position : transform.position);
        }

        /// <summary>SUNUCU: devrik arabayı doğrult (yönü korur).</summary>
        public void RightServer()
        {
            if (!IsServer) return;
            Vector3 fwd = FenerUtil.Flat(transform.forward); if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            Vector3 p = GroundAt(transform.position) + Vector3.up * 0.15f;
            TeleportServer(p, Quaternion.LookRotation(fwd.normalized, Vector3.up));
            m_Tipped.Value = false;
            Sfx.PlayNet("impact_wood", p);
        }

        void TeleportServer(Vector3 p, Quaternion r)
        {
            m_Body.linearVelocity = Vector3.zero; m_Body.angularVelocity = Vector3.zero;
            m_PrevVel = Vector3.zero; m_PrevAng = Vector3.zero; m_HasPrev = false;
            transform.SetPositionAndRotation(p, r); m_Body.position = p; m_Body.rotation = r;
            var nt = GetComponent<Unity.Netcode.Components.NetworkTransform>();
            if (nt != null && nt.IsSpawned) nt.Teleport(p, r, transform.localScale);
        }

        static Vector3 GroundAt(Vector3 p)
        {
            if (Physics.Raycast(new Vector3(p.x, p.y + 6f, p.z), Vector3.down, out var hit, 40f, Layers.OcclusionMask, QueryTriggerInteraction.Ignore)) return hit.point;
            return new Vector3(p.x, IslandShape.MeshHeight(p.x, p.z), p.z);
        }

        // ---------------------------------------------------------------- sunucu fizik
        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer) return;
            float dt = Time.fixedDeltaTime;
            ValidatePusher(m_Pusher0, 0); ValidatePusher(m_Pusher1, 1);
            LimitVelocityJump();
            m_LoadTimer -= dt;
            if (m_LoadTimer <= 0f) { m_LoadTimer = 0.25f; m_LoadMass = MeasureLoadServer(); }
            int n = PusherCount;
            if (!m_Tipped.Value && n > 0)
            {
                // [v0.15.2] sap yayı arabanın + kasadaki yükün kütlesiyle ölçeklenir (45 kg varil gelince sap "boşalmasın"/salınmasın)
                float effMass = m_Body.mass + Mathf.Min(m_LoadMass, m_Body.mass * 1.5f);
                float maxF = (n >= 2 ? 1f : 0.55f) * effMass * 14f;
                for (int h = 0; h < 2; h++)
                {
                    var pc = PlayerController.Get(PusherOf(h));
                    if (pc == null || grips[h] == null) continue;
                    Vector3 fwd = FenerUtil.Flat(pc.transform.forward).normalized;
                    Vector3 side = Vector3.Cross(Vector3.up, fwd) * (h == 0 ? -0.2f : 0.2f);
                    Vector3 target = pc.transform.position + fwd * 0.55f + side + Vector3.up * 0.85f;
                    Vector3 gp = grips[h].position;
                    Vector3 gv = m_Body.GetPointVelocity(gp);
                    Vector3 f = ((target - gp) * gripSpring - gv * gripDamper) * effMass * 0.5f;
                    f = Vector3.ClampMagnitude(f, maxF);
                    m_Body.AddForceAtPosition(f, gp, ForceMode.Force);
                }
                // hız sınırı (tek kişi yavaş)
                Vector3 v = m_Body.linearVelocity; Vector3 fv = FenerUtil.Flat(v);
                float cap = n >= 2 ? duoMaxSpeed : soloMaxSpeed;
                if (fv.magnitude > cap) { fv = fv.normalized * cap; m_Body.linearVelocity = new Vector3(fv.x, v.y, fv.z); }
            }
            // dik tutma (devrilmediyse): hafif doğrultma torku
            float upDot = Vector3.Dot(transform.up, Vector3.up);
            if (!m_Tipped.Value)
            {
                Vector3 axis = Vector3.Cross(transform.up, Vector3.up);
                m_Body.AddTorque(axis * 40f * m_Body.mass * dt * 50f * 0.02f - m_Body.angularVelocity * 0.5f * m_Body.mass * 0.02f, ForceMode.Force);
                if (upDot < 0.35f) TipServer(Vector3.zero, false);
            }
            else
            {
                m_TipTimer += dt;
                if (upDot > 0.9f && m_TipTimer > 1.5f) m_Tipped.Value = false; // kendiliğinden düzeldi
            }
            m_PrevVel = m_Body.linearVelocity; m_PrevAng = m_Body.angularVelocity; m_HasPrev = true;
        }

        // [v0.15.2 FIRLAMA FIX] tek fizik adımında ani hız KAZANCI sınırı (devrik değilken). Sap kuvvetleri adım başına ≤~1.4 m/sn
        // değiştirir; bundan büyük ani hızlanma = gömülme çözümü / kinematik itme → arabayı fırlatmasın. Yavaşlama (duvara çarpma) serbest.
        const float MaxDvStep = 2.5f, MaxDwStep = 3f;
        Vector3 m_PrevVel, m_PrevAng; bool m_HasPrev;
        float m_LoadMass, m_LoadTimer;

        void LimitVelocityJump()
        {
            if (m_Tipped.Value || !m_HasPrev || m_Body.isKinematic) return;
            Vector3 v = m_Body.linearVelocity, d = v - m_PrevVel;
            if (d.magnitude > MaxDvStep && v.magnitude > m_PrevVel.magnitude + 0.5f)
                m_Body.linearVelocity = m_PrevVel + d.normalized * MaxDvStep;
            Vector3 w = m_Body.angularVelocity, dw = w - m_PrevAng;
            if (dw.magnitude > MaxDwStep && w.magnitude > m_PrevAng.magnitude + 0.5f)
                m_Body.angularVelocity = m_PrevAng + dw.normalized * MaxDwStep;
        }

        /// <summary>SUNUCU: kasada duran (tutulmayan) eşyaların toplam kütlesi.</summary>
        float MeasureLoadServer()
        {
            float sum = 0f;
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || g.IsHeld || g.Body == null || g.IsExternallyControlled) continue;
                Vector3 l = transform.InverseTransformPoint(g.Body.worldCenterOfMass);
                if (Mathf.Abs(l.x) < 0.62f && Mathf.Abs(l.z) < 0.8f && l.y > 0.45f && l.y < 2.2f) sum += g.Mass;
            }
            return sum;
        }

        void ValidatePusher(NetworkVariable<ulong> v, int h)
        {
            if (v.Value == ulong.MaxValue) return;
            var pc = PlayerController.Get(v.Value);
            bool ok = pc != null && pc.IsSpawned && !pc.IsGhost && !pc.IsSeated && (pc.Ragdoll == null || !pc.Ragdoll.IsDown)
                      && grips[h] != null && FenerUtil.Flat(pc.transform.position - grips[h].position).magnitude < 3.0f; // [BLOK1] 2.6 → 3.0: bırakınca kısa süzülme sapı düşürmesin
            if (!ok) v.Value = ulong.MaxValue;
        }

        void OnCollisionEnter(Collision c)
        {
            if (!IsSpawned || !IsServer) return;
            float dv = c.impulse.magnitude / Mathf.Max(1f, m_Body.mass);
            if (dv < bumpThreshold) return;
            // [v0.15.2 FIRLAMA FIX] kasaya konan/düşen EŞYA "sabit engel" değildir: yerleştirme tween'inde eşya kinematikti → "sert çarpma"
            // sayılıp araba DEVRİLİYOR (yukarı fırlatma + kasadakileri saçma), sap tutanlar düşüyordu. Eşya çarpması asla devirmez;
            // yerleştirilmekte olan eşya binenleri de düşürmez.
            var item = c.rigidbody != null ? c.rigidbody.GetComponent<Grabbable>() : c.collider.GetComponentInParent<Grabbable>();
            if (item != null)
            {
                if (item.IsBeingPlaced || item.IsExternallyControlled || dv < bumpThreshold * 1.5f) return;
                EjectRidersServer(c.impulse.normalized * Mathf.Min(dv, 4f));
                Sfx.PlayNet("impact_wood", c.GetContact(0).point);
                return;
            }
            bool hard = (c.rigidbody == null || c.rigidbody.isKinematic) && c.collider.GetComponentInParent<PlayerController>() == null;
            EjectRidersServer(c.impulse.normalized * Mathf.Min(dv, 6f));
            Sfx.PlayNet("impact_wood", c.GetContact(0).point);
            if (hard && dv >= tipThreshold && !m_Tipped.Value) TipServer(c.impulse, true);
        }

        void TipServer(Vector3 impulse, bool push)
        {
            m_Tipped.Value = true; m_TipTimer = 0f;
            m_Pusher0.Value = ulong.MaxValue; m_Pusher1.Value = ulong.MaxValue;
            if (push)
            {
                Vector3 side = Vector3.Cross(Vector3.up, FenerUtil.Flat(m_Body.linearVelocity).sqrMagnitude > 0.01f ? FenerUtil.Flat(m_Body.linearVelocity).normalized : transform.forward);
                m_Body.AddTorque(transform.forward * Random.Range(-1f, 1f) * 4f + side * 3f, ForceMode.VelocityChange);
                m_Body.AddForce(Vector3.up * 2.2f, ForceMode.VelocityChange);
            }
            EjectRidersServer(Vector3.up * 3f);
            // kasadaki eşyalar saçılsın
            foreach (var g in Grabbable.All)
                if (g != null && g.IsSpawned && !g.IsHeld && g.Body != null && (g.transform.position - transform.position).sqrMagnitude < 2.2f * 2.2f)
                { g.MarkHandledServer(); g.AddImpulseServer((Random.insideUnitSphere + Vector3.up * 1.2f) * 2.5f * g.Mass); }
            Sfx.PlayNet("impact_wood", transform.position);
            Sfx.PlayNet("drop", transform.position);
        }

        void EjectRidersServer(Vector3 kick)
        {
            if (seats == null) return;
            foreach (var s in seats)
            {
                if (s == null) continue;
                var p = s.Occupant;
                if (p == null || p.Ragdoll == null) continue;
                p.Ragdoll.KnockdownServer(kick + Vector3.up * 2.5f + Random.insideUnitSphere * 1.5f, 1.4f); // sahip tarafında koltuktan kalkar
                Sfx.PlayNet("oof", p.transform.position + Vector3.up);
            }
        }

        void Update()
        {
            if (!IsSpawned) return;
            UpdateRiderCollisions();
            if (!IsServer) return;
            m_SafetyTimer -= Time.deltaTime;
            if (m_SafetyTimer <= 0f) { m_SafetyTimer = 1f; SafetyServer(); }
            m_ItemSafety -= Time.deltaTime;
            if (m_ItemSafety <= 0f) { m_ItemSafety = 2f; ItemSafetyServer(); }
        }

        /// <summary>Binenlerin kapsülü araba collider'larına çarpmasın (kinematik binici arabayı itmesin). Her istemcide.</summary>
        void UpdateRiderCollisions()
        {
            if (seats == null) return;
            foreach (var p in PlayerController.All)
            {
                if (p == null) continue;
                bool riding = false;
                foreach (var s in seats) if (s != null && s.isActiveAndEnabled && p.SeatId == s.Id && p.IsSeated) { riding = true; break; }
                foreach (var pcol in p.GetComponentsInChildren<Collider>())
                {
                    if (pcol == null || pcol.isTrigger) continue;
                    bool ign = m_Ignored.Contains(pcol);
                    if (riding == ign) continue;
                    foreach (var c in m_Colliders) if (c != null && !c.isTrigger) Physics.IgnoreCollision(pcol, c, riding);
                    if (riding) m_Ignored.Add(pcol); else m_Ignored.Remove(pcol);
                }
            }
        }

        /// <summary>SUNUCU: haritadan düştü / zemine gömüldü / sıkıştı → son iyi konuma ya da en yakın zemine.</summary>
        void SafetyServer()
        {
            Vector3 p = transform.position;
            float ground = IslandShape.MeshHeight(p.x, p.z);
            bool lost = p.y < IslandAnchors.SeaLevel - 2f || p.y < ground - 1.5f || FenerUtil.Flat(p).magnitude > IslandAnchors.PlayableRadius + 5f;
            if (lost)
            {
                Vector3 to = m_HasGood ? m_LastGood : IslandAnchors.BarnDoor + new Vector3(-3f, 0f, 0f);
                if (UnityEngine.AI.NavMesh.SamplePosition(to, out var nh, 30f, UnityEngine.AI.NavMesh.AllAreas)) to = nh.position;
                TeleportServer(to + Vector3.up * 0.3f, Quaternion.LookRotation(FenerUtil.Flat(transform.forward).sqrMagnitude > 0.01f ? FenerUtil.Flat(transform.forward) : Vector3.forward));
                m_Tipped.Value = false;
                Debug.Log("[FENER] Yük arabası güvenli zemine taşındı: " + to);
                return;
            }
            if (!m_Tipped.Value && Vector3.Dot(transform.up, Vector3.up) > 0.85f && p.y > IslandAnchors.SeaLevel + 0.3f && m_Body.linearVelocity.sqrMagnitude < 4f)
            { m_LastGood = p; m_HasGood = true; }
        }

        /// <summary>SUNUCU: zeminin altına düşen/gömülen eşyalar en yakın zemine (deniz OceanBounds'ta).</summary>
        static void ItemSafetyServer()
        {
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || g.IsHeld || g.IsExternallyControlled) continue;
                Vector3 p = g.transform.position;
                if (p.y < IslandAnchors.SeaLevel - 0.5f) continue; // deniz: OceanBounds kumsala vurdurur
                float ground = IslandShape.MeshHeight(p.x, p.z);
                if (p.y < ground - 1.2f)
                {
                    Vector3 to = new Vector3(p.x, ground + 0.6f, p.z);
                    if (UnityEngine.AI.NavMesh.SamplePosition(to, out var nh, 15f, UnityEngine.AI.NavMesh.AllAreas)) to = nh.position + Vector3.up * 0.6f;
                    g.TeleportServer(to, g.transform.rotation);
                    Debug.Log($"[FENER] Zemine gömülen eşya çıkarıldı: {g.name} → {to}");
                }
            }
        }

        /// <summary>SUNUCU: yük arabası doğur (yoksa). Ambar kapısının önüne.</summary>
        public static HandCart EnsureServer(GameObject prefab, Vector3 pos, float yaw)
        {
            if (s_All.Count > 0 || prefab == null) return s_All.Count > 0 ? s_All[0] : null;
            var no = SpawnDirector.SpawnNetworkPrefab(prefab, pos, Quaternion.Euler(0f, yaw, 0f));
            return no != null ? no.GetComponent<HandCart>() : null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();
    }
}
