// Birinci şahıs kamera: sadece sahipte Camera + AudioListener açık; fare bakışı, kafa sallanması, FOV, çömelme yüksekliği.
// Bakış eğimi (pitch) ağ üzerinden yayınlanır (uzak oyuncuların kafası/feneri doğru yöne bakar). İmleç kilidi InputBlocker'a uyar.
using Fener.Core;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Player
{
    [DefaultExecutionOrder(-40)]
    [RequireComponent(typeof(PlayerController))]
    public class PlayerLook : NetworkBehaviour
    {
        [Tooltip("Kamera kökü (oyuncunun çocuğu, \"CameraRoot\"). Yükseklik ve eğim buna uygulanır. El noktası (HandAnchor) bunun çocuğu olmalı.")]
        [SerializeField] Transform cameraRoot;
        [Tooltip("Birinci şahıs kamera (CameraRoot/Camera). Sadece sahipte açılır.")]
        [SerializeField] Camera playerCamera;
        [Tooltip("Sahip için gölge-moduna alınacak gövde renderer'ları (kendi kafanı/gövdeni görme). Boşsa dokunulmaz.")]
        [SerializeField] Renderer[] hideForOwner;
        [Tooltip("Aşağı/yukarı bakış sınırı (derece)")]
        [SerializeField] float pitchLimit = 85f;
        [Tooltip("Kafa sallanma genliği (m)")]
        [SerializeField] float bobAmplitude = 0.045f;
        [Tooltip("Kafa sallanma frekansı (adım/sn, yürürken)")]
        [SerializeField] float bobFrequency = 1.9f;
        [Tooltip("Koşarken FOV artışı (derece)")]
        [SerializeField] float sprintFovKick = 6f;
        [Tooltip("Kamera yakın kırpma düzlemi")]
        [SerializeField] float nearClip = 0.05f;

        readonly NetworkVariable<short> m_PitchNet = new NetworkVariable<short>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        PlayerController m_Controller;
        AudioListener m_Listener;
        float m_Yaw, m_Pitch;
        float m_RemotePitch;
        float m_EyeY;
        float m_BobPhase;
        Vector3 m_BobOffset;
        float m_Fov;
        bool m_CursorLocked;

        /// <summary>Bakış yönü sapması (derece, dünya).</summary>
        public float Yaw => IsOwner ? m_Yaw : transform.eulerAngles.y;
        /// <summary>Bakış eğimi (derece, + aşağı).</summary>
        public float Pitch => IsOwner || !IsSpawned ? m_Pitch : m_RemotePitch;
        public Quaternion LookRotation => Quaternion.Euler(Pitch, Yaw, 0f);
        public Vector3 LookDirection => LookRotation * Vector3.forward;
        /// <summary>Göz noktası (dünya).</summary>
        public Vector3 LookOrigin => cameraRoot != null ? cameraRoot.position : transform.position + Vector3.up * (m_Controller != null ? m_Controller.EyeHeight : 1.6f);
        public Camera Camera => playerCamera;
        public Transform CameraRoot => cameraRoot;

        void Awake()
        {
            m_Controller = GetComponent<PlayerController>();
            if (cameraRoot == null) cameraRoot = transform.Find("CameraRoot");
            if (cameraRoot == null)
            {
                cameraRoot = new GameObject("CameraRoot").transform;
                cameraRoot.SetParent(transform, false);
                cameraRoot.localPosition = Vector3.up * 1.6f;
            }
            if (playerCamera == null) playerCamera = cameraRoot.GetComponentInChildren<Camera>(true);
            if (playerCamera != null)
            {
                m_Listener = playerCamera.GetComponent<AudioListener>();
                playerCamera.enabled = false;
                if (m_Listener != null) m_Listener.enabled = false;
            }
            m_EyeY = cameraRoot.localPosition.y;
            m_Yaw = transform.eulerAngles.y;
        }

        public override void OnNetworkSpawn()
        {
            m_Yaw = transform.eulerAngles.y;
            if (IsOwner)
            {
                if (playerCamera == null)
                {
                    var go = new GameObject("Camera");
                    go.transform.SetParent(cameraRoot, false);
                    playerCamera = go.AddComponent<Camera>();
                }
                // Sahnedeki diğer kameraları/dinleyicileri kapat (menü kamerası vb.)
                foreach (var cam in FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (cam != playerCamera && cam.CompareTag("MainCamera")) cam.gameObject.SetActive(false);
                foreach (var al in FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (al != m_Listener) al.enabled = false;

                if (m_Listener == null) m_Listener = playerCamera.GetComponent<AudioListener>();
                if (m_Listener == null) m_Listener = playerCamera.gameObject.AddComponent<AudioListener>();
                playerCamera.enabled = true;
                m_Listener.enabled = true;
                playerCamera.nearClipPlane = nearClip;
                try { playerCamera.tag = "MainCamera"; } catch { }
                m_Fov = GameSettings.Fov;
                playerCamera.fieldOfView = m_Fov;
                if (hideForOwner != null)
                    foreach (var r in hideForOwner) if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
            else
            {
                if (playerCamera != null) playerCamera.enabled = false;
                if (m_Listener != null) m_Listener.enabled = false;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }

        // [TELGRAF+OMUZ] kısa kamera sarsıntısı (omuz darbesi). Yalnız sahipte uygulanır.
        float m_Shake;
        public void AddShake(float amount) { m_Shake = Mathf.Clamp01(Mathf.Max(m_Shake, amount)); if (amount >= 0.4f) LastHitTime = Time.time; }
        /// <summary>[İFADE KAMERASI] Son sert sarsıntı (darbe/tokat/omuz) zamanı — ifade kamerası iptal olur.</summary>
        public float LastHitTime { get; private set; } = -100f;

        public void SetYaw(float yaw) { m_Yaw = yaw; }
        public void SetPitch(float pitch) { m_Pitch = Mathf.Clamp(pitch, -pitchLimit, pitchLimit); }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsOwner) OwnerUpdate();
            else m_RemotePitch = Mathf.LerpAngle(m_RemotePitch, m_PitchNet.Value * 0.1f, 1f - Mathf.Exp(-15f * Time.deltaTime));
        }

        void OwnerUpdate()
        {
            UpdateCursor();
            var rag = m_Controller.Ragdoll;
            bool down = rag != null && rag.IsDown;
            Vector2 d = Fener.UI.PhotoMode.SelfieActive ? Vector2.zero : GameInput.LookDelta; // [LEFTOVERS] özçekimde fare kamerayı döndürür
            m_Pitch = Mathf.Clamp(m_Pitch - d.y, -pitchLimit, pitchLimit);
            if (!down)
            {
                m_Yaw += d.x;
                if (m_Yaw > 360f || m_Yaw < -360f) m_Yaw %= 360f;
            }
            short q = (short)Mathf.RoundToInt(m_Pitch * 10f);
            if (Mathf.Abs(q - m_PitchNet.Value) >= 5) m_PitchNet.Value = q;
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsOwner) return;
            var rag = m_Controller.Ragdoll;
            if (rag != null && rag.IsDown) return;
            m_Controller.Body.MoveRotation(Quaternion.Euler(0f, m_Yaw, 0f));
        }

        void LateUpdate()
        {
            if (!IsSpawned || cameraRoot == null) return;
            float dt = Time.deltaTime;
            float targetEye = m_Controller.EyeHeight;
            m_EyeY = FenerUtil.Damp(m_EyeY, targetEye, 12f, dt);

            if (IsOwner)
            {
                // Kafa sallanması
                bool bob = GameSettings.HeadBob && m_Controller.IsGrounded && !m_Controller.IsGhost;
                float sp = m_Controller.PlanarSpeed;
                Vector3 bobTarget = Vector3.zero;
                if (bob && sp > 0.5f)
                {
                    float freq = bobFrequency * Mathf.Clamp(sp / GameBalance.Current.walkSpeed, 0.6f, 1.7f);
                    m_BobPhase += dt * freq * Mathf.PI * 2f * 0.5f;
                    float amp = bobAmplitude * Mathf.Clamp(sp / GameBalance.Current.walkSpeed, 0.5f, 1.5f);
                    bobTarget = new Vector3(Mathf.Cos(m_BobPhase) * amp * 0.6f, Mathf.Abs(Mathf.Sin(m_BobPhase)) * amp, 0f);
                }
                m_BobOffset = FenerUtil.Damp(m_BobOffset, bobTarget, 10f, dt);

                var rag = m_Controller.Ragdoll;
                bool down = rag != null && rag.IsDown;
                cameraRoot.localPosition = new Vector3(0f, m_EyeY, 0f);
                Quaternion lookRot = Quaternion.Euler(m_Pitch, m_Yaw, 0f);
                if (down)
                {
                    // Yere serilmişken gövdeyle birlikte savrul (komik), ama tamamen değil
                    Quaternion bodyRot = transform.rotation * Quaternion.Euler(m_Pitch, 0f, 0f);
                    cameraRoot.rotation = Quaternion.Slerp(lookRot, bodyRot, 0.55f);
                }
                else cameraRoot.rotation = lookRot;
                cameraRoot.position += cameraRoot.rotation * m_BobOffset;
                if (m_Shake > 0.001f)
                {
                    float t = Time.time, k = m_Shake * m_Shake;
                    cameraRoot.rotation *= Quaternion.Euler((Mathf.PerlinNoise(t * 31f, 0.3f) - 0.5f) * 7f * k, (Mathf.PerlinNoise(0.7f, t * 29f) - 0.5f) * 7f * k, (Mathf.PerlinNoise(t * 23f, 5.1f) - 0.5f) * 5f * k);
                    m_Shake = Mathf.MoveTowards(m_Shake, 0f, dt * 2.2f);
                }

                if (playerCamera != null)
                {
                    float fovTarget = GameSettings.Fov + (m_Controller.IsSprinting ? sprintFovKick : 0f);
                    m_Fov = FenerUtil.Damp(m_Fov, fovTarget, 8f, dt);
                    playerCamera.fieldOfView = m_Fov;
                }
            }
            else
            {
                cameraRoot.localPosition = new Vector3(0f, m_EyeY, 0f);
                cameraRoot.localRotation = Quaternion.Euler(m_RemotePitch, 0f, 0f);
            }
        }

        void UpdateCursor()
        {
            bool shouldLock = !InputBlocker.CursorUnlocked;
            if (shouldLock != m_CursorLocked || (shouldLock && Cursor.lockState != CursorLockMode.Locked))
            {
                m_CursorLocked = shouldLock;
                Cursor.lockState = shouldLock ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !shouldLock;
            }
        }
    }
}
