// [OLAY YÖNETMENİ] GDD §3 ÇEKİRDEK DÖNGÜ v3 madde 8: TÜM gece taleplerini tek yerden planlar (SUNUCU, ağ durumu yok — yalnız sunucuda yaşar).
// Sistemler (arıza, telgraf, kaya düşmesi, sis dalgası, fırtına tepesi, kurulum uyarıları, şimşek, dev dalga) kendi zamanlayıcıları
// "zamanı geldi" dediğinde doğrudan başlatmaz, buraya sorar:
//   EventDirector.Request(kind, size, start, isActive, maxWait, priority, onDropped, allowInFinal) → EventTicket
//     start() true dönerse talep "çalışıyor" sayılır; isActive() false olunca (ya da ticket.End()) biter → sakin pencere başlar.
//     Sığmayan talep kuyruğa girer (öncelik, sonra yaş sırası); maxWait sn içinde başlayamazsa düşer (onDropped).
//   EventDirector.TryInstant(kind, allowInFinal) → anlık tehlikeler (şimşek, dev dalga): kuyruk yok, slot tutmaz, sakin pencere açmaz.
//   EventDirector.CanStart(size) → bilgi amaçlı.
// Kurallar: (a) aynı anda en fazla 1 BÜYÜK + 1 KÜÇÜK talep; (b) bir talep bitince aynı türde 45–90 sn SAKİN PENCERE (solo 90'a, 4 kişi
// 45'e yakın), diğer türe kısa ara (crossGap); iki talep aynı anda patlamaz (startGap); (d) posta gemisi geçişinden önceki 120 sn
// + geçiş penceresi boyunca yeni talep açılmaz (allowInFinal hariç); (f) kuyruk. Talep "takılı kalırsa" maxRun sn sonra slot boşalır.
// Test/zorla-başlat: sistemlerin Debug*/TriggerServer yolları yönetmeni ATLAR; ayrıca EventDirector.Bypass = true her talebi anında başlatır.
// Yönetmen yoksa / sunucu değilse Request start()'ı doğrudan çağırır (eski davranış).
using System;
using System.Collections.Generic;
using Fener.Core;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public enum EventSize : byte { Big = 0, Small = 1, Instant = 2 }
    public enum EventKind : byte { Breakdown = 0, Telegram = 1, Rockfall = 2, FogWave = 3, StormPeak = 4, Lightning = 5, RogueWave = 6, InstallWarning = 7, Other = 8, Sos = 9 /* [M5] Kör Gece telsiz SOS → enkaz avı */ }

    public sealed class EventTicket
    {
        public enum TicketState : byte { Queued, Running, Done, Dropped }
        static int s_NextId = 1;

        public readonly int Id = s_NextId++;
        public EventKind Kind { get; internal set; }
        public EventSize Size { get; internal set; }
        public TicketState State { get; internal set; }
        public bool IsQueued => State == TicketState.Queued;
        public bool IsRunning => State == TicketState.Running;
        /// <summary>Bitti, düştü ya da hiç başlayamadı — yeni talep açılabilir.</summary>
        public bool IsFinished => State == TicketState.Done || State == TicketState.Dropped;
        /// <summary>start() çağrıldı ve true döndü.</summary>
        public bool Started { get; internal set; }

        internal Func<bool> start, isActive;
        internal Action onDropped;
        internal float maxWait, maxRun, queuedAt, startedAt;
        internal int priority;
        internal bool allowInFinal;

        /// <summary>Talep bitti (sistem kendisi bildirir; isActive verildiyse gerek yok).</summary>
        public void End() { var d = EventDirector.Instance; if (d != null) d.EndInternal(this); else if (!IsFinished) State = TicketState.Done; }
    }

    [DefaultExecutionOrder(-50)]
    public class EventDirector : MonoBehaviour
    {
        public static EventDirector Instance { get; private set; }
        /// <summary>Test: true iken her talep kurallara bakmadan anında başlar.</summary>
        public static bool Bypass;
        /// <summary>[PLAYGROUND] true iken (Bypass değilse) hiçbir talep/anlık tehlike başlamaz: olaylar yalnız elle (zorla yollar).</summary>
        public static bool Suppress;

        [Header("Sakin pencere (aynı tür)")]
        [Tooltip("Solo oyuncuda sakin pencere (sn)")] [SerializeField] float calmSolo = 90f;
        [Tooltip("4 oyuncuda sakin pencere (sn)")] [SerializeField] float calmFull = 45f;
        [Tooltip("Sakin pencereye ± oynama (sn); sonuç 45..90'a kırpılır")] [SerializeField] float calmJitter = 10f;
        [Tooltip("Sakin pencere alt/üst sınır (sn)")] [SerializeField] Vector2 calmClamp = new Vector2(45f, 90f);
        [Header("Aralar")]
        [Tooltip("Bir talep bitince DİĞER türün beklemesi (sn)")] [SerializeField] float crossGap = 20f;
        [Tooltip("İki talebin başlangıçları arası en az (sn) — aynı anda patlamasın")] [SerializeField] float startGap = 20f;
        [Tooltip("İki anlık tehlike (şimşek/dev dalga) arası en az (sn)")] [SerializeField] float instantGap = 25f;
        [Tooltip("Bir talep başladıktan sonra anlık tehlike için bekleme (sn)")] [SerializeField] float instantAfterStart = 12f;
        [Header("Final")]
        [Tooltip("Posta gemisi geçişinden önce sessizlik (sn)")] [SerializeField] float finalQuietSeconds = 120f;
        [Tooltip("Geçişten sonra sessizliğin sürdüğü ek süre (geçiş penceresinin yarısına eklenir, sn)")] [SerializeField] float finalTail = 5f;
        [Tooltip("[M6] Büyük Final gecesinde ara posta gemilerinden önce sessizlik (sn); amiral gemisi finalQuietSeconds")] [SerializeField] float finaleMailQuietSeconds = 45f;
        [Header("Güvenlik")]
        [Tooltip("Varsayılan: çalışan talep bu kadar sn sonra slotu bırakır")] [SerializeField] float defaultMaxRun = 300f;
        [Tooltip("Şafağa bu kadar sn kala kuyruk boşaltılır (yeni talep yok)")] [SerializeField] float noneBeforeDawn = 30f;

        readonly List<EventTicket> m_Queue = new List<EventTicket>();
        EventTicket m_Big, m_Small;
        float m_BigFreeAt, m_SmallFreeAt, m_LastStart = -999f, m_LastInstant = -999f;
        float m_Now;

        // ---------------------------------------------------------------- bilgi
        public EventTicket RunningBig => m_Big;
        public EventTicket RunningSmall => m_Small;
        public int QueuedCount => m_Queue.Count;
        /// <summary>Şu an final öncesi sessizlikte mi?</summary>
        public static bool InFinalQuiet => Instance != null && Instance.ComputeFinalQuiet();

        static bool IsServer => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;

        static EventDirector Ensure()
        {
            if (Instance != null) return Instance;
            if (!IsServer) return null;
            var go = new GameObject("EventDirector");
            return go.AddComponent<EventDirector>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnEnable()
        {
            NightManager.OnNightStartedServer += HandleReset;
            NightManager.OnNightEndedServer += HandleNightEnded;
            NightManager.OnRunResetServer += HandleReset;
        }

        void OnDisable()
        {
            NightManager.OnNightStartedServer -= HandleReset;
            NightManager.OnNightEndedServer -= HandleNightEnded;
            NightManager.OnRunResetServer -= HandleReset;
        }

        void HandleNightEnded(bool success) => HandleReset();

        void HandleReset()
        {
            foreach (var t in m_Queue) t.State = EventTicket.TicketState.Dropped;
            m_Queue.Clear();
            if (m_Big != null) m_Big.State = EventTicket.TicketState.Done;
            if (m_Small != null) m_Small.State = EventTicket.TicketState.Done;
            m_Big = m_Small = null;
            m_BigFreeAt = m_SmallFreeAt = 0f; m_LastStart = -999f; m_LastInstant = -999f;
        }

        // ---------------------------------------------------------------- API
        /// <summary>SUNUCU: talep aç. Kurallar izin veriyorsa start() hemen çağrılır, yoksa kuyruğa girer.
        /// isActive: talebin sürdüğünü söyler (false → biter). maxWait: kuyrukta en çok bekleme (≤0: yalnız şimdi).
        /// priority: büyük önce. allowInFinal: final sessizliğinde de açılabilir.</summary>
        public static EventTicket Request(EventKind kind, EventSize size, Func<bool> start, Func<bool> isActive = null,
            float maxWait = 180f, int priority = 0, Action onDropped = null, bool allowInFinal = false, float maxRun = -1f)
        {
            var t = new EventTicket
            {
                Kind = kind, Size = size, start = start, isActive = isActive, onDropped = onDropped,
                maxWait = maxWait, priority = priority, allowInFinal = allowInFinal, State = EventTicket.TicketState.Queued,
            };
            // [PLAYGROUND] kendiliğinden olay yok (F4 menüsünün zorla yolları yönetmeni zaten atlar)
            if (Suppress && !Bypass) { t.State = EventTicket.TicketState.Dropped; return t; }
            var d = Ensure();
            if (d == null || Bypass || size == EventSize.Instant)
            {
                // yönetmen yok (istemci / test sahnesi) ya da zorla: eski davranış
                bool ok = SafeStart(t);
                t.State = ok && d != null && size != EventSize.Instant ? EventTicket.TicketState.Running : EventTicket.TicketState.Done;
                if (t.IsRunning) d.Occupy(t, true);
                return t;
            }
            t.maxRun = maxRun > 0f ? maxRun : d.defaultMaxRun;
            t.queuedAt = d.m_Now;
            if (d.Allowed(t) && !d.HasHigherQueued(t)) { d.Begin(t); return t; }
            if (maxWait <= 0f) { t.State = EventTicket.TicketState.Dropped; return t; }
            d.m_Queue.Add(t);
            Debug.Log($"[FENER] Olay yönetmeni: {kind} ({size}) kuyruğa girdi (kuyruk {d.m_Queue.Count})");
            return t;
        }

        /// <summary>SUNUCU: şimdi başlayabiliyorsa başlat, yoksa hiç (kuyruk yok). Başladı mı?</summary>
        public static bool TryStartNow(EventKind kind, EventSize size, Func<bool> start, Func<bool> isActive = null, bool allowInFinal = false, float maxRun = -1f)
        {
            return Request(kind, size, start, isActive, 0f, 100, null, allowInFinal, maxRun).Started;
        }

        /// <summary>[M6] SUNUCU: SENARYO talebi (Büyük Final perdeleri). Zamanı senaryo belirler: sakin pencere / startGap / kuyruk yok,
        /// BÜYÜK slotu tutar; slotta başka büyük talep çalışıyorsa slotu bırakır (o sistem kendi işini sürdürür, yalnız yeni büyük talep açılmaz).
        /// Final sessizliğine (allowInFinal değilse), şafak sınırına ve Suppress'e uyar → o an olmazsa Dropped döner (çağıran sonra tekrar dener).</summary>
        public static EventTicket Scenario(EventKind kind, Func<bool> start, Func<bool> isActive = null, float maxRun = -1f, bool allowInFinal = false)
        {
            var t = new EventTicket
            {
                Kind = kind, Size = EventSize.Big, start = start, isActive = isActive,
                maxWait = 0f, priority = 1000, allowInFinal = allowInFinal, State = EventTicket.TicketState.Queued,
            };
            if (Suppress && !Bypass) { t.State = EventTicket.TicketState.Dropped; return t; }
            var d = Ensure();
            if (d == null || Bypass)
            {
                bool ok = SafeStart(t);
                t.State = ok && d != null ? EventTicket.TicketState.Running : EventTicket.TicketState.Done;
                if (t.IsRunning) d.Occupy(t, true);
                return t;
            }
            t.maxRun = maxRun > 0f ? maxRun : d.defaultMaxRun;
            t.queuedAt = d.m_Now;
            var nm = NightManager.Instance;
            if ((nm != null && nm.IsNight && nm.SecondsUntilDawn < d.noneBeforeDawn) || (!allowInFinal && d.ComputeFinalQuiet()))
            { t.State = EventTicket.TicketState.Dropped; return t; }
            bool started = SafeStart(t);
            if (!started) { t.State = EventTicket.TicketState.Done; return t; }
            if (d.m_Big != null && d.m_Big.IsRunning)
            {
                Debug.Log($"[FENER] Olay yönetmeni: senaryo {kind} için {d.m_Big.Kind} büyük slotu bıraktı");
                d.m_Big.State = EventTicket.TicketState.Done;
            }
            d.m_Big = null;
            d.Occupy(t, false);
            Debug.Log($"[FENER] Olay yönetmeni: SENARYO {kind} başladı");
            return t;
        }

        /// <summary>[M6] SUNUCU: önümüzdeki sn boyunca yeni BÜYÜK talep başlamasın (senaryo perdesine yer aç).</summary>
        public static void HoldBig(float seconds)
        {
            var d = Instance;
            if (d == null || seconds <= 0f) return;
            d.m_BigFreeAt = Mathf.Max(d.m_BigFreeAt, d.m_Now + seconds);
        }

        /// <summary>SUNUCU: anlık tehlike (şimşek, dev dalga) şimdi olabilir mi? true dönerse kaydedildi say.</summary>
        public static bool TryInstant(EventKind kind, bool allowInFinal = false)
        {
            if (Suppress && !Bypass) return false; // [PLAYGROUND]
            var d = Ensure();
            if (d == null || Bypass) return true;
            if (d.m_Now - d.m_LastInstant < d.instantGap) return false;
            if (d.m_Now - d.m_LastStart < d.instantAfterStart) return false;
            if (!allowInFinal && d.ComputeFinalQuiet()) return false;
            d.m_LastInstant = d.m_Now;
            return true;
        }

        /// <summary>Bu boyutta yeni bir talep şimdi başlayabilir mi (bilgi / sistem ön kontrolü)?</summary>
        public static bool CanStart(EventSize size, bool allowInFinal = false)
        {
            if (Suppress && !Bypass) return false; // [PLAYGROUND]
            var d = Instance;
            if (d == null || Bypass) return true;
            return d.Allowed(new EventTicket { Size = size, allowInFinal = allowInFinal });
        }

        // ---------------------------------------------------------------- iç
        static bool SafeStart(EventTicket t)
        {
            bool ok;
            if (t.start == null) ok = true;
            else
            {
                try { ok = t.start(); }
                catch (Exception e) { Debug.LogException(e); ok = false; }
            }
            t.Started = ok;
            return ok;
        }

        bool HasHigherQueued(EventTicket t)
        {
            foreach (var q in m_Queue) if (q.Size == t.Size && q.priority >= t.priority) return true;
            return false;
        }

        bool Allowed(EventTicket t)
        {
            var nm = NightManager.Instance;
            if (nm != null && nm.IsNight && nm.SecondsUntilDawn < noneBeforeDawn) return false;
            if (!t.allowInFinal && ComputeFinalQuiet()) return false;
            if (m_Now - m_LastStart < startGap) return false;
            if (t.Size == EventSize.Big) return m_Big == null && m_Now >= m_BigFreeAt;
            if (t.Size == EventSize.Small) return m_Small == null && m_Now >= m_SmallFreeAt;
            return true;
        }

        void Begin(EventTicket t)
        {
            m_Queue.Remove(t);
            bool ok = SafeStart(t);
            if (!ok) { t.State = EventTicket.TicketState.Done; return; }
            Occupy(t, false);
        }

        void Occupy(EventTicket t, bool forced)
        {
            t.State = EventTicket.TicketState.Running;
            t.startedAt = m_Now;
            if (t.maxRun <= 0f) t.maxRun = defaultMaxRun;
            m_LastStart = m_Now;
            // zorla başlayan da slotu tutar (doluysa eskisinin üstüne yazmaz: eskisi kendi bitişini bekler)
            if (t.Size == EventSize.Big) { if (m_Big == null || !forced) m_Big = t; }
            else if (t.Size == EventSize.Small) { if (m_Small == null || !forced) m_Small = t; }
            Debug.Log($"[FENER] Olay yönetmeni: {t.Kind} ({t.Size}) BAŞLADI{(forced ? " (zorla)" : "")} @ {m_Now:F0}");
        }

        internal void EndInternal(EventTicket t)
        {
            if (t == null || t.IsFinished) return;
            if (t.IsQueued) { m_Queue.Remove(t); t.State = EventTicket.TicketState.Dropped; return; }
            t.State = EventTicket.TicketState.Done;
            float calm = CalmSeconds();
            if (t == m_Big)
            {
                m_Big = null;
                m_BigFreeAt = Mathf.Max(m_BigFreeAt, m_Now + calm);
                m_SmallFreeAt = Mathf.Max(m_SmallFreeAt, m_Now + crossGap);
            }
            else if (t == m_Small)
            {
                m_Small = null;
                m_SmallFreeAt = Mathf.Max(m_SmallFreeAt, m_Now + calm);
                m_BigFreeAt = Mathf.Max(m_BigFreeAt, m_Now + crossGap);
            }
            Debug.Log($"[FENER] Olay yönetmeni: {t.Kind} ({t.Size}) bitti → {calm:F0} sn sakin pencere");
        }

        float CalmSeconds()
        {
            var nm = NightManager.Instance;
            int pc = nm != null ? nm.PlayerCount : 1;
            float k = Mathf.Clamp01((pc - 1) / 3f);
            float c = Mathf.Lerp(calmSolo, calmFull, k) + UnityEngine.Random.Range(-calmJitter, calmJitter);
            return Mathf.Clamp(c, calmClamp.x, calmClamp.y);
        }

        bool ComputeFinalQuiet()
        {
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return false;
            float el = nm.NightElapsed;
            bool finale = FinaleDirector.IsFinaleIndex(nm.NightIndex);
            foreach (var s in Ship.All)
            {
                if (s == null || !s.IsSpawned || !s.IsMail || s.PassElapsed <= 0f) continue;
                if (s.State != ShipState.Sailing) continue;
                float tail = s.WindowSeconds * 0.5f + finalTail; // [M6] amiral gemisinin penceresi daha uzun
                // [M6] Büyük Final: tam 2 dk sessizlik amiral gemisinden önce; ara posta gemileri kısa sessizlik (perdelere yer kalsın)
                float quiet = finale && !s.IsFlagship ? finaleMailQuietSeconds : finalQuietSeconds;
                float d = s.PassElapsed - el;
                if (d <= quiet && d >= -tail) return true;
            }
            return false;
        }

        void Update()
        {
            if (!IsServer) return;
            m_Now += Time.deltaTime;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return;

            // çalışanlar: bitti mi?
            CheckRunning(m_Big);
            CheckRunning(m_Small);

            if (m_Queue.Count == 0) return;
            // eskiyenleri at
            for (int i = m_Queue.Count - 1; i >= 0; i--)
            {
                var q = m_Queue[i];
                if (q.IsFinished) { m_Queue.RemoveAt(i); continue; }
                if (m_Now - q.queuedAt > q.maxWait)
                {
                    m_Queue.RemoveAt(i);
                    q.State = EventTicket.TicketState.Dropped;
                    Debug.Log($"[FENER] Olay yönetmeni: {q.Kind} ({q.Size}) {q.maxWait:F0} sn bekledi, düştü");
                    try { q.onDropped?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
                }
            }
            // en öncelikli + en eski uygun talebi başlat (karede en çok bir)
            EventTicket best = null;
            foreach (var q in m_Queue)
            {
                if (!Allowed(q)) continue;
                if (best == null || q.priority > best.priority || (q.priority == best.priority && q.queuedAt < best.queuedAt)) best = q;
            }
            if (best != null) Begin(best);
        }

        void CheckRunning(EventTicket t)
        {
            if (t == null || !t.IsRunning) { if (t != null && t.IsFinished) Release(t); return; }
            float age = m_Now - t.startedAt;
            bool over = age > t.maxRun;
            if (!over && t.isActive != null && age > 0.5f)
            {
                try { over = !t.isActive(); } catch (Exception e) { Debug.LogException(e); over = true; }
            }
            if (over) EndInternal(t);
        }

        // dışarıdan End() ile kapanmış ama slotta duran ticket
        void Release(EventTicket t)
        {
            if (t == m_Big) m_Big = null;
            if (t == m_Small) m_Small = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; Bypass = false; }
    }
}
