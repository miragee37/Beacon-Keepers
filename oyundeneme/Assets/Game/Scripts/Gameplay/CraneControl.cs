// [M3] Kule vinci kontrol tetiği: tamburun sağ yarısı (sar), sol yarısı (sal), kumsal platformundaki sinyal zili. Bkz. TowerCrane.cs.
// İngiliz anahtarı elde + halat yıpranmış/kopuk → tambur tetikleri "halatı onar" olur (3.5 sn basılı tut).
using Fener.Core;
using Fener.Items;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public class CraneControl : MonoBehaviour, IHoldInteractable
    {
        public enum Role { Raise = 0, Lower = 1, Bell = 2 }
        [SerializeField] Role role;
        [SerializeField] TowerCrane crane;

        public Role ControlRole => role;
        bool Drum => role == Role.Raise || role == Role.Lower;

        static bool HasWrench(PlayerController p) => p != null && p.Inventory != null && p.Inventory.HasEquipped<Wrench>();
        bool Repairing(PlayerController p) => Drum && crane != null && crane.RopeState != TowerCrane.Fray.Ok && HasWrench(p);

        public string GetPrompt(PlayerController viewer)
        {
            var c = crane;
            if (viewer == null || viewer.IsGhost || c == null || !c.IsComplete) return "";
            if (role == Role.Bell) return Loc.T("crane.bell");
            var st = c.RopeState;
            if (Repairing(viewer)) return Loc.T("p.holdE") + " " + Loc.T("crane.repair");
            if (st == TowerCrane.Fray.Snapped) return Loc.T("crane.needWrenchSnap");
            string fray = st == TowerCrane.Fray.Frayed ? " " + Loc.T("crane.frayedHint") : "";
            if (role == Role.Raise)
            {
                if (c.IsAtTop && c.Raisers == 0) return Loc.T("crane.atTop") + fray;
                return Loc.T("p.holdE") + " " + Loc.F("crane.raise", c.Raisers, 2) + fray;
            }
            if (c.IsAtBottom && c.Lowerers == 0) return Loc.T("crane.atBottom") + fray;
            return Loc.T("p.holdE") + " " + Loc.T("crane.lower") + fray;
        }

        public bool CanInteract(PlayerController viewer)
        {
            var c = crane;
            if (viewer == null || viewer.IsGhost || c == null || !c.IsComplete) return false;
            if (role == Role.Bell) return true;
            if (Repairing(viewer)) return true;
            if (c.RopeState == TowerCrane.Fray.Snapped) return false;
            return role == Role.Raise ? !(c.IsAtTop && c.Raisers == 0) : !(c.IsAtBottom && c.Lowerers == 0);
        }

        public float HoldDuration => role == Role.Bell ? 0f : (Repairing(PlayerController.Local) ? 3.5f : 600f);

        public void OnInteractServer(ulong clientId)
        {
            var c = crane;
            if (c == null) return;
            var p = PlayerController.Get(clientId);
            if (role == Role.Bell) { c.RingBellServer(clientId); return; }
            if (Repairing(p)) c.RepairServer(clientId);
        }

        public void OnHoldStartServer(ulong clientId)
        {
            if (!Drum || crane == null) return;
            if (Repairing(PlayerController.Get(clientId))) return;
            crane.HoldServer(clientId, role == Role.Raise, true);
        }

        public void OnHoldEndServer(ulong clientId, bool completed) { if (Drum && crane != null) crane.HoldServer(clientId, role == Role.Raise, false); }
    }
}
