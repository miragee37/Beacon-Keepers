// Envanter (GDD 3): 3 alet slotu (1-2-3 / tekerlek), F el fenerini aç/kapa, LMB alet kullan veya boş elle tokat, RMB aleti bırak.
// Slotlar sunucu yazımlı ağ değişkenleridir (geç katılanlar görür); seçili slot sahip yazımlıdır. Hayalet olunca/ayrılınca aletler düşer.
using System;
using Fener.Core;
using Fener.Items;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerInventory : NetworkBehaviour
    {
        public const int SlotCount = 3;

        [Tooltip("Eldeki alet noktası. Birinci şahıs için CameraRoot'un çocuğu olmalı (ör. yerel konum 0.28, -0.32, 0.5).")]
        [SerializeField] Transform handAnchor;
        [Tooltip("Kemer noktası (gövdenin çocuğu, ör. 0.22, 0.95, 0.18). Seçili olmayan fener burada asılı durur.")]
        [SerializeField] Transform beltAnchor;

        readonly NetworkVariable<ulong> m_Slot0 = new NetworkVariable<ulong>(0);
        readonly NetworkVariable<ulong> m_Slot1 = new NetworkVariable<ulong>(0);
        readonly NetworkVariable<ulong> m_Slot2 = new NetworkVariable<ulong>(0);
        readonly NetworkVariable<sbyte> m_Selected = new NetworkVariable<sbyte>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        PlayerController m_Controller;
        float m_LastSlap = -10f;

        public Transform HandAnchor => handAnchor;
        public Transform BeltAnchor => beltAnchor;
        /// <summary>Seçili slot (0-2), -1 = eller boş.</summary>
        public int SelectedSlot => m_Selected.Value;
        public ToolItem EquippedTool => SelectedSlot >= 0 ? GetTool(SelectedSlot) : null;
        public bool HasFreeSlot => FreeSlotCount > 0;
        public int FreeSlotCount { get { int n = 0; for (int i = 0; i < SlotCount; i++) if (GetTool(i) == null) n++; return n; } }
        /// <summary>Envanter veya seçim değişti (tüm istemcilerde). HUD dinler.</summary>
        public event Action OnInventoryChanged;
        /// <summary>Tüm istemcilerde: oyuncu tokat attı.</summary>
        public static event Action<PlayerController> OnAnySlap;

        void Awake()
        {
            m_Controller = GetComponent<PlayerController>();
            if (handAnchor == null)
            {
                var look = GetComponent<PlayerLook>();
                Transform parent = look != null && look.CameraRoot != null ? look.CameraRoot : transform;
                handAnchor = parent.Find("HandAnchor");
                if (handAnchor == null)
                {
                    handAnchor = new GameObject("HandAnchor").transform;
                    handAnchor.SetParent(parent, false);
                    handAnchor.localPosition = parent == transform ? new Vector3(0.28f, 1.3f, 0.5f) : new Vector3(0.28f, -0.32f, 0.5f);
                }
            }
            if (beltAnchor == null)
            {
                beltAnchor = transform.Find("BeltAnchor");
                if (beltAnchor == null)
                {
                    beltAnchor = new GameObject("BeltAnchor").transform;
                    beltAnchor.SetParent(transform, false);
                    beltAnchor.localPosition = new Vector3(0.22f, 0.95f, 0.18f);
                }
            }
        }

        public override void OnNetworkSpawn()
        {
            m_Slot0.OnValueChanged += HandleSlot; m_Slot1.OnValueChanged += HandleSlot; m_Slot2.OnValueChanged += HandleSlot;
            m_Selected.OnValueChanged += HandleSelected;
            NotifyChanged();
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer) DropAllServer();
            m_Slot0.OnValueChanged -= HandleSlot; m_Slot1.OnValueChanged -= HandleSlot; m_Slot2.OnValueChanged -= HandleSlot;
            m_Selected.OnValueChanged -= HandleSelected;
        }

        void HandleSlot(ulong a, ulong b) => NotifyChanged();
        void HandleSelected(sbyte a, sbyte b) => NotifyChanged();
        internal void NotifyChanged() => OnInventoryChanged?.Invoke();

        NetworkVariable<ulong> SlotVar(int i) => i == 0 ? m_Slot0 : (i == 1 ? m_Slot1 : m_Slot2);

        public ToolItem GetTool(int slot)
        {
            if (!IsSpawned || slot < 0 || slot >= SlotCount) return null;
            ulong id = SlotVar(slot).Value;
            if (id == 0 || NetworkManager == null || NetworkManager.SpawnManager == null) return null;
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var no) && no != null)
            {
                var t = no.GetComponent<ToolItem>();
                if (t != null && t.HolderClientId == OwnerClientId) return t;
            }
            return null;
        }

        public int IndexOf(ToolItem t)
        {
            if (t == null) return -1;
            for (int i = 0; i < SlotCount; i++) if (SlotVar(i).Value == t.NetworkObjectId) return i;
            return -1;
        }

        public T FindTool<T>() where T : ToolItem
        {
            for (int i = 0; i < SlotCount; i++) if (GetTool(i) is T t) return t;
            return null;
        }
        public bool HasTool<T>() where T : ToolItem => FindTool<T>() != null;
        public bool HasEquipped<T>() where T : ToolItem => EquippedTool is T;

        /// <summary>Aletin takılacağı nokta ve görünürlüğü (ToolItem.LateUpdate çağırır).</summary>
        public Transform GetAnchorFor(ToolItem t, out bool visible, out bool onBelt)
        {
            bool carrying = m_Controller.Carry != null && m_Controller.Carry.IsCarrying;
            bool ghost = m_Controller.IsGhost;
            bool equipped = EquippedTool == t;
            if (ghost) { visible = false; onBelt = true; return beltAnchor; }
            if (equipped && !carrying) { visible = true; onBelt = false; return handAnchor; }
            onBelt = true;
            // [v0.13] Yalnız SEÇİLİ slottaki alet görünür. Eskiden seçili olmayan fener kemerde asılı (ve ışığı açık) kalıyordu;
            // birinci şahısta aşağı bakınca kemerdeki fener kameranın dibinde "elde" gibi görünüyordu (şiş + fener birlikte).
            // Seçili alet bir şey taşırken kemere iner (fener ışığı yanık kalır) — bunu yalnız başkaları görür, kendi kameramızda gizli.
            visible = equipped && t.ShowOnBelt && (!IsOwner || ThirdPersonView);
            return beltAnchor;
        }

        EmoteCamera m_EmoteCam;
        /// <summary>Sahip kendini üçüncü şahıstan görüyor mu (ifade kamerası).</summary>
        bool ThirdPersonView
        {
            get { if (m_EmoteCam == null) m_EmoteCam = GetComponent<EmoteCamera>(); return m_EmoteCam != null && m_EmoteCam.IsShowing; }
        }

        // ---------------------------------------------------------------- sahip girdisi
        void Update()
        {
            if (!IsSpawned || !IsOwner) return;
            if (InputBlocker.IsBlocked || m_Controller.IsGhost) return;
            if (Fener.UI.PhotoMode.SelfieActive) return; // [LEFTOVERS] özçekimde LMB deklanşördür
            if (m_Controller.Ragdoll != null && m_Controller.Ragdoll.IsDown) return;

            if (GameInput.Slot1Pressed) ToggleSelect(0);
            else if (GameInput.Slot2Pressed) ToggleSelect(1);
            else if (GameInput.Slot3Pressed) ToggleSelect(2);
            int scroll = GameInput.ScrollStep;
            if (scroll != 0) CycleSelection(-scroll);

            if (GameInput.LanternPressed)
            {
                var lantern = FindTool<Lantern>();
                // [v0.13] seçili olmayan fener gizli + sönük: F feneri ele alır ve yakar; eldeyse aç/kapa
                if (lantern != null)
                {
                    if (EquippedTool != lantern) { Select(IndexOf(lantern)); if (!lantern.IsOn) lantern.RequestToggle(); }
                    else lantern.RequestToggle();
                }
            }

            bool carrying = m_Controller.Carry != null && m_Controller.Carry.IsCarrying;
            if (carrying) return; // LMB/RMB taşımaya ait

            var tool = EquippedTool;
            if (GameInput.PrimaryPressed)
            {
                if (tool != null) tool.UsePrimaryLocal(m_Controller);
                else if (m_Controller.IsSprinting && BashReady) TryBash(); // [TELGRAF+OMUZ] koşarken boş el → omuz
                else TrySlap();
            }
            if (GameInput.SecondaryPressed && tool != null) DropToolRpc(SelectedSlot);
            // [LEFTOVERS] G: eldeki aleti fırlat (basılı tut → güç)
            if (tool != null && GameInput.ThrowToolHeld) { m_ToolCharging = true; m_ToolCharge = Mathf.Min(1f, m_ToolCharge + Time.deltaTime / Mathf.Max(0.1f, GameBalance.Current.throwChargeTime)); }
            else if (m_ToolCharging)
            {
                if (tool != null) ThrowToolRpc(SelectedSlot, m_ToolCharge, m_Controller.Look != null ? m_Controller.Look.LookDirection : transform.forward);
                m_ToolCharging = false; m_ToolCharge = 0f;
            }
        }

        bool m_ToolCharging; float m_ToolCharge;
        /// <summary>SAHİP: alet fırlatma şarjı (0-1), nişangâh halkası için.</summary>
        public float ToolThrowCharge01 => m_ToolCharging ? m_ToolCharge : 0f;

        [Rpc(SendTo.Server)]
        void ThrowToolRpc(int slot, float charge, Vector3 dir, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId || m_Controller.IsGhost) return;
            var t = GetTool(slot);
            if (t == null) return;
            var b = GameBalance.Current;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;
            Vector3 pos = transform.position + Vector3.up * (m_Controller.EyeHeight - 0.25f) + dir * 0.7f;
            float speed = Mathf.Lerp(b.throwMinSpeed, b.throwMaxSpeed, Mathf.Clamp01(charge)) * 0.85f;
            t.DropServer(pos, Quaternion.LookRotation(dir), dir * speed + Vector3.up * 1.2f + FenerUtil.Flat(m_Controller.Velocity) * 0.5f);
            t.MarkThrownServer(OwnerClientId);
            Sfx.PlayNet(Sfx.Throw, pos);
        }

        /// <summary>SAHİP: slot seç (aynı slot tekrar → eller boş).</summary>
        public void ToggleSelect(int slot)
        {
            if (!IsOwner) return;
            Select(m_Selected.Value == slot ? -1 : slot);
        }

        public void Select(int slot)
        {
            if (!IsOwner || !IsSpawned) return;
            slot = Mathf.Clamp(slot, -1, SlotCount - 1);
            if (m_Selected.Value != slot) m_Selected.Value = (sbyte)slot;
        }

        void CycleSelection(int dir)
        {
            int cur = m_Selected.Value;
            for (int k = 0; k < SlotCount + 1; k++)
            {
                cur += dir;
                if (cur >= SlotCount) cur = -1;
                if (cur < -1) cur = SlotCount - 1;
                if (cur == -1 || GetTool(cur) != null) break;
            }
            Select(cur);
        }

        void TrySlap()
        {
            var b = GameBalance.Current;
            if (Time.time - m_LastSlap < b.slapCooldown) return;
            m_LastSlap = Time.time;
            if (m_Controller.Emotes != null) m_Controller.Emotes.PlaySlapLocal();
            var look = m_Controller.Look;
            Vector3 dir = look != null ? look.LookDirection : transform.forward;
            if (m_Controller.RaycastFromEyes(b.slapRange, out RaycastHit hit, 0.25f))
            {
                var no = hit.collider.GetComponentInParent<NetworkObject>();
                if (no != null && no.IsSpawned) SlapRpc(new NetworkObjectReference(no), true, hit.point, dir);
                else { Sfx.Play(Sfx.Slap, hit.point, 0.6f); SlapRpc(default, false, hit.point, dir); }
            }
            else SlapRpc(default, false, Vector3.zero, dir);
            LocalProfile.Current.ModifyStats(s => s.slaps++, false);
        }

        [Rpc(SendTo.Server)]
        void SlapRpc(NetworkObjectReference target, bool hasTarget, Vector3 point, Vector3 dir, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId || m_Controller.IsGhost) return;
            SlapFxRpc();
            if (!hasTarget) return;
            var go = HitResolver.Resolve(target);
            if (go == null || go == gameObject) return;
            var b = GameBalance.Current;
            if (!HitResolver.InRange(transform.position + Vector3.up * 1.2f, go, point, b.slapRange)) return;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;
            var info = new HitInfo { point = point, direction = dir, force = b.slapImpulse, attackerClientId = OwnerClientId, kind = HitKind.Slap };
            // Tokat oyuncuları yere sermez, sadece iter
            var otherPlayer = go.GetComponentInParent<PlayerController>();
            if (otherPlayer != null)
            {
                if (!otherPlayer.IsGhost) { otherPlayer.PushServer(dir * 3f + Vector3.up * 1f); Sfx.PlayNet(Sfx.Slap, point); }
                return;
            }
            if (HitResolver.ApplyServer(go, info, 0f, false)) Sfx.PlayNet(Sfx.Slap, point);
        }

        // ================================================================== [TELGRAF+OMUZ] koşarak omuz atma
        float m_LastBash = -100f, m_ServerLastBash = -100f;
        /// <summary>SAHİP: omuz hazır mı (bekleme bitti).</summary>
        public bool BashReady => Time.time - m_LastBash >= GameBalance.Current.bashCooldown;
        public float BashCooldown01 => Mathf.Clamp01((Time.time - m_LastBash) / Mathf.Max(0.01f, GameBalance.Current.bashCooldown));
        /// <summary>Tüm istemcilerde: (saldıran, vurulan ya da null).</summary>
        public static event Action<PlayerController, PlayerController> OnAnyBash;
        static readonly RaycastHit[] s_BashHits = new RaycastHit[16];

        /// <summary>SAHİP: omuz at (koşarken, eller boş). Koşu yönünde kısa atılma, hedef sunucuda doğrulanır.</summary>
        public void TryBash()
        {
            if (!IsOwner || m_Controller.IsGhost || !BashReady) return;
            var b = GameBalance.Current;
            m_LastBash = Time.time;
            Vector3 dir = FenerUtil.Flat(m_Controller.Velocity);
            if (dir.sqrMagnitude < 0.5f) dir = FenerUtil.Flat(m_Controller.Look != null ? m_Controller.Look.LookDirection : transform.forward);
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.forward;
            m_Controller.ConsumeStaminaLocal(b.bashStaminaCost * b.staminaMax);
            m_Controller.Body.AddForce(dir * 2.5f, ForceMode.VelocityChange); // atılma
            if (m_Controller.Emotes != null) m_Controller.Emotes.PlaySlapLocal();
            // hedef: göğüs hizasında koşu yönüne kalın tarama, en yakın ağ nesnesi (kendisi hariç)
            Vector3 o = transform.position + Vector3.up * 1.0f - dir * 0.25f;
            int mask = ~((1 << Layers.Ghost) | (1 << Layers.Water) | (1 << Layers.IgnoreRaycast));
            int n = Physics.SphereCastNonAlloc(o, 0.45f, dir, s_BashHits, b.bashRange + 0.25f, mask, QueryTriggerInteraction.Ignore);
            NetworkObject best = null; float bd = float.MaxValue; Vector3 bp = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                var h = s_BashHits[i];
                if (h.collider == null || h.collider.transform.IsChildOf(transform)) continue;
                var no = h.collider.GetComponentInParent<NetworkObject>();
                if (no == null || !no.IsSpawned || no == NetworkObject) continue;
                bool valid = no.GetComponent<PlayerController>() != null || no.GetComponentInChildren<IHittable>() != null || no.GetComponent<Grabbable>() != null;
                if (!valid) continue;
                float d = h.distance;
                if (d < bd) { bd = d; best = no; bp = h.point == Vector3.zero ? no.transform.position : h.point; }
            }
            BashRpc(best != null ? new NetworkObjectReference(best) : default, best != null, bp, dir);
            LocalProfile.Current.ModifyStats(s => s.slaps++, false);
        }

        [Rpc(SendTo.Server)]
        void BashRpc(NetworkObjectReference target, bool hasTarget, Vector3 point, Vector3 dir, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId || m_Controller.IsGhost) return;
            if (m_Controller.Ragdoll != null && m_Controller.Ragdoll.IsDown) return;
            var b = GameBalance.Current;
            if (Time.time - m_ServerLastBash < b.bashCooldown * 0.75f) return; // gecikme payı
            m_ServerLastBash = Time.time;
            dir = FenerUtil.Flat(dir); dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.forward;
            PlayerController victim = null; bool landed = false;
            if (hasTarget)
            {
                var go = HitResolver.Resolve(target);
                if (go != null && go != gameObject)
                {
                    Vector3 to = FenerUtil.Flat(go.transform.position - transform.position);
                    float dist = to.magnitude, ang = dist > 0.01f ? Vector3.Angle(dir, to) : 0f;
                    bool inReach = dist <= b.bashRange + 1.5f && (ang <= b.bashMaxAngle || dist < 1f);
                    if (inReach)
                    {
                        var pc = go.GetComponentInParent<PlayerController>();
                        if (pc != null)
                        {
                            if (!pc.IsGhost && pc != m_Controller && pc.Ragdoll != null)
                            {
                                pc.Ragdoll.KnockdownServer(dir * b.bashPlayerForce + Vector3.up * 3.2f, b.bashKnockdownSeconds);
                                victim = pc; landed = true;
                                var nm = Fener.Gameplay.NightManager.Instance;
                                if (nm != null) nm.RecordBashServer(OwnerClientId);
                            }
                        }
                        else
                        {
                            var info = new HitInfo { point = point, direction = (dir + Vector3.up * 0.35f).normalized, force = b.bashImpulse, attackerClientId = OwnerClientId, kind = HitKind.Kick };
                            landed = HitResolver.ApplyServer(go, info, 0f, false);
                        }
                    }
                }
            }
            if (landed)
            {
                Vector3 at = victim != null ? victim.transform.position + Vector3.up * 1.2f : point;
                Sfx.PlayNet(Sfx.Slap, at);
                if (victim != null) Sfx.PlayNet("oof", at);
            }
            else if (UnityEngine.Random.value < b.bashMissFallChance && m_Controller.Ragdoll != null)
                m_Controller.Ragdoll.KnockdownServer(dir * 2.2f + Vector3.up * 1.2f, b.bashMissFallSeconds); // tökezledi
            BashFxRpc(victim != null ? new NetworkObjectReference(victim.NetworkObject) : default, victim != null, landed);
            Debug.Log($"[FENER] Omuz: {m_Controller.Nickname} → {(victim != null ? victim.Nickname : (landed ? "nesne" : "boşluk"))}");
        }

        [Rpc(SendTo.ClientsAndHost)]
        void BashFxRpc(NetworkObjectReference victimRef, bool hasVictim, bool landed)
        {
            if (!IsOwner && m_Controller.Emotes != null) m_Controller.Emotes.PlaySlapLocal();
            PlayerController victim = null;
            if (hasVictim && victimRef.TryGet(out NetworkObject vno) && vno != null) victim = vno.GetComponent<PlayerController>();
            if (victim != null)
            {
                Fener.Visual.ParticlePresets.SpawnDizzyStars(victim.transform, GameBalance.Current.bashKnockdownSeconds + 0.6f);
                if (victim.IsOwner && victim.Look != null) victim.Look.AddShake(1f);
            }
            if (IsOwner && m_Controller.Look != null) m_Controller.Look.AddShake(landed ? 0.45f : 0.2f);
            try { OnAnyBash?.Invoke(m_Controller, victim); } catch (Exception e) { Debug.LogException(e); }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void SlapFxRpc()
        {
            if (!IsOwner && m_Controller.Emotes != null) m_Controller.Emotes.PlaySlapLocal();
            OnAnySlap?.Invoke(m_Controller);
        }

        [Rpc(SendTo.Server)]
        void DropToolRpc(int slot, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId) return;
            var t = GetTool(slot);
            if (t == null) return;
            Vector3 fwd = m_Controller.Look != null ? m_Controller.Look.LookDirection : transform.forward;
            Vector3 pos = transform.position + Vector3.up * (m_Controller.EyeHeight - 0.3f) + FenerUtil.Flat(fwd).normalized * 0.6f;
            t.DropServer(pos, Quaternion.LookRotation(FenerUtil.Flat(fwd).sqrMagnitude > 0.01f ? FenerUtil.Flat(fwd) : Vector3.forward), fwd * 2.5f);
            Sfx.PlayNet(Sfx.Drop, pos);
        }

        [Rpc(SendTo.Owner)]
        void AutoSelectRpc(int slot)
        {
            if (m_Selected.Value < 0 || GetTool(m_Selected.Value) == null) Select(slot);
        }

        // ---------------------------------------------------------------- sunucu API
        /// <summary>SUNUCU: aleti envantere ekle. Boş slot yoksa veya alet başkasındaysa false.</summary>
        public bool TryAddServer(ToolItem t)
        {
            if (!IsServer || t == null || !t.IsSpawned || t.IsHeld || !t.CanPickup || m_Controller.IsGhost) return false;
            int free = -1;
            for (int i = 0; i < SlotCount; i++) if (GetTool(i) == null) { free = i; break; }
            if (free < 0) return false;
            SlotVar(free).Value = t.NetworkObjectId;
            t.SetHolderServer(OwnerClientId);
            AutoSelectRpc(free);
            Sfx.PlayNet(Sfx.Grab, t.transform.position);
            return true;
        }

        /// <summary>SUNUCU: aleti slotundan çıkarır (bırakmaz). ToolItem.DropServer kullanır.</summary>
        internal void ClearSlotOfServer(ToolItem t)
        {
            if (!IsServer || t == null) return;
            for (int i = 0; i < SlotCount; i++) if (SlotVar(i).Value == t.NetworkObjectId) SlotVar(i).Value = 0;
        }

        /// <summary>SUNUCU: tüm aletleri oyuncunun etrafına bırak (hayalet olma, ayrılma).</summary>
        public void DropAllServer()
        {
            if (!IsServer) return;
            for (int i = 0; i < SlotCount; i++)
            {
                var t = GetTool(i);
                if (t == null) { if (IsSpawned) SlotVar(i).Value = 0; continue; }
                Vector3 off = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 0.5f;
                Vector3 pos = transform.position + Vector3.up * 1f + off;
                t.DropServer(pos, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f), off * 2f + Vector3.up * 1.5f);
            }
        }

        void LateUpdate()
        {
            if (!IsServer || !IsSpawned) return;
            // Despawn olmuş aletlerin slotlarını temizle
            for (int i = 0; i < SlotCount; i++)
            {
                var v = SlotVar(i);
                if (v.Value != 0 && GetTool(i) == null) v.Value = 0;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { OnAnySlap = null; }
    }
}
