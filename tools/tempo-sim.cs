using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

// Beacon Keepers tempo simÃ¼lasyonu (oyun kodundan baÄŸÄ±msÄ±z model; EventDirector + kaynak zamanlayÄ±cÄ±larÄ±).
public static class TempoSim2
{
    public enum Mode { Pre, Cur, New }
    enum Size { Big, Small }

    class P // mod parametreleri
    {
        public bool director;
        public float calmSolo, calmFull, calmJit, calmMin, calmMax; // bÃ¼yÃ¼k sonrasÄ± (Cur: her iki tÃ¼r)
        public float smallGapSolo, smallGapFull;                   // kÃ¼Ã§Ã¼k sonrasÄ± (Cur: calm)
        public float crossGap, startGap;
        public int[] smallSlots; public int maxConc;
        public float installHold;
        public bool telegramSmall;
        public float bdFirst, bdFirstJit, bdMin, bdMax; public float[] bdPlayerScale; public float lateFactor; public int[] bdMaxSim;
        public float tgFirst, tgFirstJit; public int tgMin, tgMax; public int[] tgExtra;
    }

    static P Params(Mode m)
    {
        var p = new P();
        p.director = m != Mode.Pre;
        p.bdFirst = 45; p.bdFirstJit = 20; p.bdMin = 60; p.bdMax = 120; p.bdPlayerScale = new float[] { 1, 1, 1, 1 }; p.lateFactor = 1f; p.bdMaxSim = new[] { 2, 2, 2, 2 };
        p.tgFirst = 35; p.tgFirstJit = 20; p.tgMin = 2; p.tgMax = 4; p.tgExtra = new[] { 0, 0, 1, 1 };
        p.calmSolo = 90; p.calmFull = 45; p.calmJit = 10; p.calmMin = 45; p.calmMax = 90;
        p.smallGapSolo = -1; p.smallGapFull = -1; p.crossGap = 20; p.startGap = 20; p.smallSlots = new[] { 1, 1, 1, 1 }; p.maxConc = 99;
        p.installHold = 9999; p.telegramSmall = false;
        if (m == Mode.New)
        {
            p.calmSolo = NV("calmSolo", 50); p.calmFull = NV("calmFull", 30); p.calmJit = 6; p.calmMin = 20; p.calmMax = 60;
            p.smallGapSolo = NV("smallGapSolo", 15); p.smallGapFull = NV("smallGapFull", 6); p.crossGap = 6; p.startGap = NV("startGap", 6);
            p.smallSlots = new[] { 2, 2, 3, 3 }; p.maxConc = 3; p.installHold = 45; p.telegramSmall = true;
            p.bdFirst = NV("bdFirst", 25); p.bdFirstJit = 12; p.bdMin = NV("bdMin", 45); p.bdMax = NV("bdMax", 90);
            p.bdPlayerScale = new float[] { 1.1f, 1f, 0.85f, 0.75f }; p.lateFactor = NV("late", 0.8f); p.bdMaxSim = new[] { 2, 2, 3, 3 };
            p.tgFirst = NV("tgFirst", 15); p.tgFirstJit = 12; p.tgMin = (int)NV("tgMin", 3); p.tgMax = (int)NV("tgMax", 5); p.tgExtra = new[] { 0, 0, 1, 2 };
        }
        return p;
    }
    public static Dictionary<string, float> Ov = new Dictionary<string, float>();
    static float NV(string k, float d) { float v; return Ov.TryGetValue(k, out v) ? v : d; }

    class Ticket
    {
        public string kind; public Size size; public float queuedAt, maxWait, maxRun, startedAt; public int prio; public bool allowFinal;
        public Func<float, bool> start; public Func<bool> active; public Action dropped; public bool running, done;
    }

    class World
    {
        public Random r; public Mode mode; public P p; public int pc; public int night; public float D; public float now;
        public List<float> mail = new List<float>(); public List<float> mailQuiet = new List<float>(); public List<float> mailTail = new List<float>();
        public List<Ticket> queue = new List<Ticket>(); public Ticket big; public List<Ticket> small = new List<Ticket>();
        public float bigFree, smallFree, lastStart = -999;
        public List<KeyValuePair<float, string>> jobs = new List<KeyValuePair<float, string>>();
        public List<float[]> intervals = new List<float[]>(); // aktif iÅŸ aralÄ±klarÄ± (baÅŸla, bit)
        public float U(float a, float b) { return a + (float)r.NextDouble() * (b - a); }
        public void Job(string k, float dur) { jobs.Add(new KeyValuePair<float, string>(now, k)); intervals.Add(new[] { now, now + dur }); }

        public bool FinalQuiet()
        {
            for (int i = 0; i < mail.Count; i++) { float d = mail[i] - now; if (d <= mailQuiet[i] && d >= -mailTail[i]) return true; }
            return false;
        }
        int Running() { return (big != null ? 1 : 0) + small.Count; }
        float Calm() { float k = Math.Min(1f, Math.Max(0f, (pc - 1) / 3f)); float c = p.calmSolo + (p.calmFull - p.calmSolo) * k + U(-p.calmJit, p.calmJit); return Math.Max(p.calmMin, Math.Min(p.calmMax, c)); }
        float SmallGap() { if (p.smallGapSolo < 0) return Calm(); float k = Math.Min(1f, Math.Max(0f, (pc - 1) / 3f)); return p.smallGapSolo + (p.smallGapFull - p.smallGapSolo) * k; }
        bool Allowed(Ticket t)
        {
            if (D - now < 30) return false;
            if (!t.allowFinal && FinalQuiet()) return false;
            if (now - lastStart < p.startGap) return false;
            if (Running() >= p.maxConc) return false;
            if (t.size == Size.Big) return big == null && now >= bigFree;
            return small.Count < p.smallSlots[pc - 1] && now >= smallFree;
        }
        bool HigherQueued(Ticket t) { foreach (var q in queue) if (q.size == t.size && q.prio >= t.prio) return true; return false; }
        void Begin(Ticket t)
        {
            queue.Remove(t);
            if (!t.start(now)) { t.done = true; return; }
            t.running = true; t.startedAt = now; lastStart = now;
            if (t.size == Size.Big) big = t; else small.Add(t);
        }
        public Ticket Request(string kind, Size size, Func<float, bool> start, Func<bool> active, float maxWait, int prio, Action dropped, bool allowFinal, float maxRun)
        {
            var t = new Ticket { kind = kind, size = size, start = start, active = active, maxWait = maxWait, prio = prio, dropped = dropped, allowFinal = allowFinal, maxRun = maxRun, queuedAt = now };
            if (mode == Mode.New && kind.StartsWith("kurulum")) t.maxRun = Math.Min(t.maxRun, p.installHold);
            if (!p.director) { t.done = !start(now); t.running = !t.done; t.startedAt = now; return t; }
            if (Allowed(t) && !HigherQueued(t)) { Begin(t); return t; }
            if (maxWait <= 0) { t.done = true; return t; }
            queue.Add(t); return t;
        }
        public Ticket Scenario(string kind, Func<float, bool> start, Func<bool> active)
        {
            var t = new Ticket { kind = kind, size = Size.Big, start = start, active = active, maxRun = 240, queuedAt = now };
            if (FinalQuiet() || D - now < 30) { t.done = true; return t; }
            if (!start(now)) { t.done = true; return t; }
            t.running = true; t.startedAt = now; lastStart = now;
            if (p.director) { if (big != null) big.done = true; big = t; }
            return t;
        }
        public void HoldBig(float s) { bigFree = Math.Max(bigFree, now + s); }
        void End(Ticket t)
        {
            t.running = false; t.done = true;
            if (t == big) { big = null; bigFree = Math.Max(bigFree, now + Calm()); smallFree = Math.Max(smallFree, now + p.crossGap); }
            else if (small.Remove(t)) { smallFree = Math.Max(smallFree, now + SmallGap()); bigFree = Math.Max(bigFree, now + p.crossGap); }
        }
        public void Tick()
        {
            if (!p.director) return;
            if (big != null && (big.done || now - big.startedAt > big.maxRun || (now - big.startedAt > 0.5f && !big.active()))) { if (big.done) big = null; else End(big); }
            foreach (var s in small.ToArray()) if (now - s.startedAt > s.maxRun || (now - s.startedAt > 0.5f && !s.active())) End(s);
            for (int i = queue.Count - 1; i >= 0; i--) { var q = queue[i]; if (now - q.queuedAt > q.maxWait) { queue.RemoveAt(i); q.done = true; if (q.dropped != null) q.dropped(); } }
            Ticket best = null;
            foreach (var q in queue) { if (!Allowed(q)) continue; if (best == null || q.prio > best.prio || (q.prio == best.prio && q.queuedAt < best.queuedAt)) best = q; }
            if (best != null) Begin(best);
        }
    }

    static readonly float[] Durs = { 1200, 1200, 1500, 1500, 1500 };
    static readonly float[] Mail1 = { 0.8f, 0.8f, 0.76f, 0.8f, 0.35f };
    static readonly float[] Mail2 = { 0, 0, 0.84f, 0, 0.6f };
    static readonly float[] TgDur = { 200, 210, 150, 260, 160, 100, 280 };

    public class Res { public float maxGapNF; public float first, avgGap, maxGap, idleMax, jobs, maxConc, tg, bd, inst, big; }

    static Res RunOne(Mode mode, int night, int pc, int seed)
    {
        var w = new World { r = new Random(seed), mode = mode, p = Params(mode), pc = pc, night = night, D = Durs[night] };
        var p = w.p; var r = w.r; float D = w.D; bool finale = night == 4;
        // posta gemileri
        if (Mail1[night] > 0) { w.mail.Add(Mail1[night] * D); w.mailQuiet.Add(finale ? 45 : 120); w.mailTail.Add(25); }
        if (Mail2[night] > 0) { w.mail.Add(Mail2[night] * D); w.mailQuiet.Add(finale ? 45 : 120); w.mailTail.Add(25); }
        if (finale) { w.mail.Add(0.88f * D); w.mailQuiet.Add(120); w.mailTail.Add(35); }
        var mailJobs = w.mail.Select(m => m - 60).ToList();
        // bonus gemiler
        var ships = new List<float>(); int ns = r.Next(2, 5); float sa = 0.08f, sz = 0.72f, seg = (sz - sa) / ns;
        for (int i = 0; i < ns; i++) { float t = (sa + seg * (i + w.U(0.15f, 0.85f))) * D; if (!w.mail.Any(mp => t > mp - 150 && t < mp + 40)) ships.Add(t); }
        // telgraf planÄ±
        int n = r.Next(p.tgMin, p.tgMax + 1) + p.tgExtra[pc - 1]; n = (int)Math.Round(n * (1 + (Math.Min(4f, D / 600f) - 1) * 0.5f));
        float first = p.tgFirst + (float)r.NextDouble() * p.tgFirstJit; float span = Math.Max(30, D * 0.8f - first); float step = span / Math.Max(1, n);
        var tgSched = new List<float>(); for (int i = 0; i < n; i++) tgSched.Add((mode == Mode.New && i == 0) ? first : first + i * step + (float)r.NextDouble() * step * 0.4f);
        var tgEnd = new List<float>(); var usedTypes = new HashSet<int>(); Ticket tgTicket = null;
        // arÄ±za
        float bdNext = p.bdFirst + w.U(0, p.bdFirstJit); var bdEnd = new List<float>(); Ticket bdTicket = null;
        float fixA = pc == 1 ? 35 : pc == 2 ? 25 : 20, fixB = pc == 1 ? 75 : pc == 2 ? 55 : 45;
        // kurulumlar (varsayÄ±m: G1 yok, G2 jeneratÃ¶r, G3 jen+boru, G4/G5 jen+boru+yaÄŸlayÄ±cÄ±)
        float fault = finale ? 1.7f : 1f; bool gen = night >= 1, pipe = night >= 2, oil = night >= 3; bool storm = night == 2;
        float genRun = 0, genClogAt = w.U(180, 320); float genEnd = -1; Ticket genT = null;
        float pipeNext = w.U(240, 420); float pipeEnd = -1; Ticket pipeT = null;
        float oilAt = 0.55f * D / fault; bool oilDone = false; float oilEnd = -1; Ticket oilT = null;
        // bÃ¼yÃ¼k olaylar
        float rockAt = night == 1 ? 0.3f * D - 4 : -1; float rockEnd = -1; Ticket rockT = null;
        float fogAt = night == 1 ? 0.55f * D : -1; float fogEnd = -1;
        float[] sosAt = night == 3 ? new[] { 0.22f * D, 0.55f * D } : new float[0]; bool[] sosDone = new bool[2]; float sosEnd = -1; Ticket sosT = null;
        // fÄ±rtÄ±na segmentleri (Gece 3)
        var segA = new List<float>(); var segB = new List<float>(); var segPh = new List<int>(); // 0 build,1 mod,2 peak,3 lull
        if (storm) { float t = Math.Max(60, 0.1f * D); segA.Add(0); segB.Add(t); segPh.Add(0); int k = 0; while (t < D && k < 64) { int ph = k % 3 == 0 ? 1 : k % 3 == 1 ? 2 : 3; float len = ph == 1 ? w.U(40, 80) : ph == 2 ? w.U(60, 100) : w.U(60, 95); segA.Add(t); segB.Add(t + len); segPh.Add(ph); t += len; k++; } }
        var peakGranted = new HashSet<int>(); Ticket peakT = null; int peakIdx = -1;
        // final perdeleri
        float[] actAt = finale ? new[] { 0.2f * D, 0.4f * D, 0.64f * D } : new float[0]; float[] actLen = { 100, 120, 155 }; int[] actSt = new int[3]; bool[] held = new bool[3]; float[] actEnd = new float[3];

        float dt = 0.5f; int maxConc = 0;
        for (w.now = 0; w.now < D; w.now += dt)
        {
            float now = w.now;
            foreach (var s in ships.Where(s => s >= now && s < now + dt)) w.Job("gemi", 60);
            foreach (var s in mailJobs.Where(s => s >= now && s < now + dt)) w.Job("posta", 90);
            // telgraf
            tgEnd.RemoveAll(e => e <= now);
            if (tgSched.Count > 0 && now >= tgSched[0] && tgEnd.Count < 2 && (tgTicket == null || tgTicket.done || tgTicket.running))
            {
                tgSched.RemoveAt(0); float myEnd = 0;
                tgTicket = w.Request("telgraf", p.telegramSmall ? Size.Small : Size.Big, tt =>
                {
                    var c = Enumerable.Range(0, 7).Where(x => x != 5 && !usedTypes.Contains(x)).ToList(); if (c.Count == 0) return false;
                    int ty = c[w.r.Next(c.Count)]; usedTypes.Add(ty); float d = TgDur[ty]; float life = w.r.NextDouble() < 0.8 ? d * w.U(0.35f, 0.9f) : d;
                    myEnd = tt + life; tgEnd.Add(myEnd); w.Job("telgraf", life); return true;
                }, () => w.now < myEnd, 240, 0, null, false, 320);
            }
            // arÄ±za
            bdEnd.RemoveAll(e => e <= now);
            if (bdNext >= 0) { bdNext -= dt; if (bdNext <= 0)
            {
                float scale = Math.Max(0.5f, 1f - 0.1f * night) * p.bdPlayerScale[pc - 1] * (1f + (p.lateFactor - 1f) * (now / D));
                bdNext = w.U(p.bdMin, p.bdMax) * scale;
                if (D - now >= 30 && !(bdTicket != null && !bdTicket.done && !bdTicket.running))
                {
                    if (bdEnd.Count >= p.bdMaxSim[pc - 1]) bdNext = Math.Min(bdNext, 15);
                    else { float myEnd = 0; bdTicket = w.Request("arÄ±za", Size.Small, tt => { if (bdEnd.Count >= p.bdMaxSim[pc - 1]) return false; float fx = w.U(fixA, fixB); myEnd = tt + fx; bdEnd.Add(myEnd); w.Job("arÄ±za", fx); return true; }, () => w.now < myEnd, 120, 0, null, false, 240); }
                }
            } }
            // jeneratÃ¶r tÄ±kanmasÄ±
            if (gen) { if (genEnd < 0 || now > genEnd) { if (genEnd > 0 && now > genEnd) { genEnd = -1; genRun = 0; genClogAt = w.U(180, 320); }
                    genRun += dt * fault;
                    if (genEnd < 0 && genRun >= genClogAt && (genT == null || genT.done)) { genT = w.Request("kurulum:jeneratÃ¶r", Size.Small, tt => { genEnd = tt + w.U(35, 80); w.Job("kurulum", genEnd - tt); return true; }, () => w.now < genEnd, 300, 0, null, false, 180); } } }
            if (pipe) { if (pipeEnd > 0 && now > pipeEnd) pipeEnd = -1;
                if (pipeEnd < 0) { pipeNext -= dt * (storm ? 2 : 1) * fault; if (pipeNext <= 0 && (pipeT == null || pipeT.done)) { pipeNext = w.U(240, 420); pipeT = w.Request("kurulum:boru", Size.Small, tt => { pipeEnd = tt + w.U(30, 70); w.Job("kurulum", pipeEnd - tt); return true; }, () => w.now < pipeEnd, 240, 0, null, false, 240); } } }
            if (oil && !oilDone && now >= oilAt && (oilT == null || oilT.done)) { oilDone = true; oilT = w.Request("kurulum:yaÄŸ", Size.Small, tt => { oilEnd = tt + w.U(40, 140); w.Job("kurulum", oilEnd - tt); return true; }, () => w.now < oilEnd, 600, 0, null, false, 180); }
            // kaya dÃ¼ÅŸmesi
            if (rockAt > 0 && now >= rockAt && rockT == null) rockT = w.Request("kaya", Size.Big, tt => { rockEnd = tt + 4 + w.U(50, 150); w.Job("kaya", rockEnd - tt); return true; }, () => w.now < rockEnd, 300, 10, null, false, 180);
            if (fogAt > 0 && now >= fogAt) { fogAt = -1; w.Request("sis dalgasÄ±", Size.Big, tt => { fogEnd = tt + 90; w.Job("sis dalgasÄ±", 90); return true; }, () => w.now < fogEnd, 300, 10, null, false, 300); }
            for (int i = 0; i < sosAt.Length; i++) if (!sosDone[i] && now >= sosAt[i] && (sosT == null || sosT.done) && now > sosEnd) { sosDone[i] = true; sosT = w.Request("SOS", Size.Big, tt => { sosEnd = tt + w.U(20, 80) + w.U(120, 300); w.Job("SOS", sosEnd - tt); return true; }, () => w.now < sosEnd, 240, 3, null, false, 450); break; }
            // fÄ±rtÄ±na tepeleri
            if (storm)
            {
                int idx = -1; for (int i = 0; i < segA.Count; i++) if (now >= segA[i] && now < segB[i]) { idx = i; break; }
                int k2 = idx + 1;
                if (idx >= 0 && k2 < segPh.Count && segPh[k2] == 2 && segA[k2] - now <= 21)
                {
                    if (peakT == null || peakT.done || peakIdx != k2)
                    {
                        peakIdx = k2; int kk = k2;
                        peakT = w.Request("fÄ±rtÄ±na tepesi", Size.Big, tt => { peakGranted.Add(kk); w.Job("fÄ±rtÄ±na tepesi", segB[kk] - tt); return true; }, () => kk < segB.Count && w.now < segB[kk], 150, 5, () => { segPh[kk] = 1; }, true, 150);
                    }
                    if (!peakGranted.Contains(k2) && !peakT.done) { segB[idx] += dt; for (int i = k2; i < segA.Count; i++) { segA[i] += dt; segB[i] += dt; } }
                }
            }
            // final perdeleri
            for (int i = 0; i < actAt.Length; i++)
            {
                if (actSt[i] == 0) { if (!held[i] && now >= actAt[i] - 75) { held[i] = true; w.HoldBig(80); } if (now >= actAt[i]) { int ii = i; var t = w.Scenario("perde" + (i + 1), tt => { actEnd[ii] = tt + actLen[ii]; w.Job("final perdesi", actLen[ii]); return true; }, () => w.now < actEnd[ii]); if (!t.done || t.running) actSt[i] = 1; } }
            }
            w.Tick();
            int act = w.intervals.Count(iv => iv[0] <= now && iv[1] > now);
            maxConc = Math.Max(maxConc, act);
        }
        var js = w.jobs.Select(j => j.Key).OrderBy(x => x).ToList();
        var res = new Res();
        res.jobs = js.Count; res.first = js.Count > 0 ? js[0] : D; res.maxConc = maxConc;
        var gaps = new List<float>(); for (int i = 1; i < js.Count; i++) gaps.Add(js[i] - js[i - 1]);
        if (js.Count > 0) gaps.Add(Math.Max(0, (D - 60) - js[js.Count - 1]));
        float mnf = 0; for (int i = 1; i < js.Count; i++) { float a = js[i - 1], b = js[i]; bool ov = false; for (int m = 0; m < w.mail.Count; m++) if (a < w.mail[m] + w.mailTail[m] && b > w.mail[m] - w.mailQuiet[m]) ov = true; if (!ov) mnf = Math.Max(mnf, b - a); } res.maxGapNF = mnf;
        res.avgGap = gaps.Count > 0 ? gaps.Average() : D; res.maxGap = gaps.Count > 0 ? gaps.Max() : D;
        // boÅŸ sÃ¼re: hiÃ§bir iÅŸ aktif deÄŸilken en uzun aralÄ±k
        float idle = 0, cur = 0; for (float t = 0; t < D - 30; t += 1f) { if (w.intervals.Any(iv => iv[0] <= t && iv[1] > t)) cur = 0; else { cur += 1; idle = Math.Max(idle, cur); } }
        res.idleMax = idle;
        res.tg = w.jobs.Count(j => j.Value == "telgraf"); res.bd = w.jobs.Count(j => j.Value == "arÄ±za"); res.inst = w.jobs.Count(j => j.Value == "kurulum");
        res.big = w.jobs.Count(j => j.Value == "kaya" || j.Value == "sis dalgasÄ±" || j.Value == "fÄ±rtÄ±na tepesi" || j.Value == "SOS" || j.Value == "final perdesi");
        return res;
    }

    public static string Run(int seeds, string nightsCsv, string pcsCsv, string modesCsv)
    {
        var sb = new StringBuilder();
        sb.AppendLine("mod  gece oyuncu | ilk(sn) | iÅŸ | ort boÅŸluk | en uzun(ort/p90) | boÅŸ en uzun | aynÄ± anda max | telgraf arÄ±za kurulum bÃ¼yÃ¼k");
        foreach (var ms in modesCsv.Split(','))
            foreach (var ns in nightsCsv.Split(','))
                foreach (var ps in pcsCsv.Split(','))
                {
                    var mode = (Mode)Enum.Parse(typeof(Mode), ms); int night = int.Parse(ns) - 1, pc = int.Parse(ps);
                    var rs = Enumerable.Range(0, seeds).Select(s => RunOne(mode, night, pc, 1000 + s * 7919)).ToList();
                    var mg = rs.Select(x => x.maxGap).OrderBy(x => x).ToList();
                    sb.AppendLine(string.Format("{0,-4} G{1}   {2}P     | {3,6:F0} | {4,4:F1} | {5,6:F0} | {6,4:F0} / {7,4:F0} | {14,6:F0} | {8,6:F0} | {9,4:F1} | {10,4:F1} {11,4:F1} {12,4:F1} {13,4:F1}",
                        ms, night + 1, pc, rs.Average(x => x.first), rs.Average(x => x.jobs), rs.Average(x => x.avgGap), rs.Average(x => x.maxGap), mg[(int)(mg.Count * 0.9)],
                        rs.Average(x => x.idleMax), rs.Average(x => x.maxConc), rs.Average(x => x.tg), rs.Average(x => x.bd), rs.Average(x => x.inst), rs.Average(x => x.big), rs.Average(x => x.maxGapNF)));
                }
        return sb.ToString();
    }
}


