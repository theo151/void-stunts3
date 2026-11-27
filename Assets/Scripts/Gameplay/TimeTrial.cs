using System.Collections.Generic;
using UnityEngine;

namespace VoidStunts
{
    /// <summary>
    /// Lap timing for a race track: ordered checkpoint gates (must be taken in order), lap and split times, ghost-free deltas
    /// against the best lap's splits, best lap / best race in PlayerPrefs, and respawn at the last gate taken.
    /// </summary>
    public class TimeTrial
    {
        readonly Track tr; readonly CarController car; readonly Scoring sc; readonly string id;
        public int lap = 1, next = 1; public float total, lapT; public bool finished;
        public readonly List<float> laps = new();
        public float bestLap, bestRace; float[] bestSplits; readonly float[] splits;
        readonly float[] side; int lastGate;
        public float delta = float.NaN, deltaShow; public string lastSplit = "";
        public System.Action<int, float, float> onGate;          // gate index, lap time, delta (NaN if none)
        public System.Action<int, float, bool> onLap;            // finished lap number, lap time, new best
        public System.Action onFinish; public System.Action onReset;

        public TimeTrial(Track t, CarController c, Scoring s, string levelId)
        {
            tr = t; car = c; sc = s; id = levelId; splits = new float[t.cps.Count]; side = new float[t.cps.Count];
            for (int i = 0; i < side.Length; i++) side[i] = float.NaN;
            bestLap = PlayerPrefs.GetFloat("vs.lap." + id, 0); bestRace = PlayerPrefs.GetFloat("vs.race." + id, 0);
            var str = PlayerPrefs.GetString("vs.splits." + id, "");
            if (str.Length > 0) { var p = str.Split(','); if (p.Length == splits.Length) { bestSplits = new float[p.Length]; for (int i = 0; i < p.Length; i++) float.TryParse(p[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out bestSplits[i]); } }
            sc.autoSafe = false; SetSafe(0);
        }

        void SetSafe(int gate) { lastGate = gate; var (p, yaw) = tr.Spawn(tr.cps[gate], gate == 0 ? 8 : 0); sc.safeP = p; sc.safeYaw = yaw; }

        public void Tick(float dt)
        {
            if (finished) return;
            total += dt; lapT += dt; deltaShow = Mathf.Max(0, deltaShow - dt);
            var pos = car.rb.position;
            // fell into the canyon: straight back to the last gate (the car keeps none of its speed)
            if (pos.y < 6) { sc.Respawn(); onReset?.Invoke(); }
            for (int k = 0; k < tr.cps.Count; k++)
            {
                int i = tr.cps[k]; var g = tr.p[i]; var n = tr.t[i];
                float sd = Vector3.Dot(pos - g, n);
                var rel = pos - g - n * sd; float lat = Vector3.Dot(rel, tr.r[i]), up = Vector3.Dot(rel, tr.u[i]);
                bool inside = Mathf.Abs(lat) < tr.w[i] / 2 + 2.5f && up > -3 && up < 12;
                if (inside && !float.IsNaN(side[k]) && side[k] < 0 && sd >= 0) Cross(k);
                side[k] = inside ? sd : float.NaN;
            }
        }

        void Cross(int k)
        {
            if (k != next) return;   // gates must be taken in order; crossing the wrong one does nothing
            if (k == 0)
            {
                // lap complete
                splits[0] = lapT; float lt = lapT; laps.Add(lt); bool best = bestLap <= 0 || lt < bestLap;
                if (best) { bestLap = lt; bestSplits = (float[])splits.Clone(); PlayerPrefs.SetFloat("vs.lap." + id, lt); PlayerPrefs.SetString("vs.splits." + id, Join(bestSplits)); PlayerPrefs.Save(); }
                delta = bestSplits != null && !best ? lt - bestSplits[0] : float.NaN; deltaShow = 3;
                onLap?.Invoke(lap, lt, best);
                if (lap >= tr.laps)
                {
                    finished = true;
                    if (bestRace <= 0 || total < bestRace) { bestRace = total; PlayerPrefs.SetFloat("vs.race." + id, total); PlayerPrefs.Save(); }
                    onFinish?.Invoke(); return;
                }
                lap++; lapT = 0; next = 1; SetSafe(0); return;
            }
            splits[k] = lapT; delta = bestSplits != null && bestSplits[k] > 0 ? lapT - bestSplits[k] : float.NaN; deltaShow = 2.4f;
            onGate?.Invoke(k, lapT, delta);
            SetSafe(k); next = (k + 1) % tr.cps.Count;
        }
        public bool NewRaceBest => finished && Mathf.Approximately(bestRace, total);

        static string Join(float[] a) { var s = new string[a.Length]; for (int i = 0; i < a.Length; i++) s[i] = a[i].ToString("0.000", System.Globalization.CultureInfo.InvariantCulture); return string.Join(",", s); }
        public static string Fmt(float t) { if (t <= 0 || float.IsNaN(t)) return "--:--.--"; int m = (int)(t / 60); float s = t - m * 60; return m + ":" + s.ToString("00.00", System.Globalization.CultureInfo.InvariantCulture); }
        public static string Delta(float d) => float.IsNaN(d) ? "" : (d < 0 ? "−" : "+") + Mathf.Abs(d).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    }
}
