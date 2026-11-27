using System.Collections.Generic;
using UnityEngine;

namespace VoidStunts
{
    /// <summary>The racing line: arc-length samples with a banked frame, used for building, checkpoints and respawns.</summary>
    public class Track
    {
        public readonly List<Vector3> p = new(), t = new(), r = new(), u = new();
        public readonly List<float> s = new(), w = new();
        public readonly List<byte> flag = new();   // 1 = gap after this sample, 2 = tunnel
        public readonly List<int> cps = new();      // checkpoint sample indices; cps[0] is start/finish
        public float length; public int laps = 3;
        public int Count => p.Count;
        public int Wrap(int i) => ((i % Count) + Count) % Count;
        public (Vector3 pos, float yaw) Spawn(int sample, float back = 0)
        {
            int i = Wrap(sample - Mathf.RoundToInt(back / 2f));
            var f = t[i]; return (p[i] + u[i] * .9f, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg);
        }
    }

    /// <summary>
    /// VOID LINE — a 3.6 km time-trial circuit through the dusk megacity of the style frames: an elevated start straight in a
    /// canyon of overgrown brutalist towers, a climbing helix round a tower, a rooftop gap jump, a tunnel through the base of a
    /// megastructure, plaza S-bends under cherry trees, a jump shortcut that skips a 300 m detour, and a long fast return.
    /// </summary>
    public class TrackLevel : Level
    {
        public override string Id => "voidline";
        public override string Name => "VOID LINE";
        public override string Blurb => "3.6 KM CIRCUIT · TIME TRIAL";
        public override bool IsRace => true;
        public override int Atmosphere => 5; // EMBER
        public override (string, string)[] Goals => new[] {
            ("lap", "FINISH A LAP"), ("gap", "CLEAR THE ROOFTOP GAP"), ("shortcut", "LAND THE SHORTCUT"), ("rings", "FLY THROUGH 5 RINGS"), ("flip", "LAND A FLIP OR ROLL"), ("combo", "HIT A ×4 COMBO") };

        public Track track;
        LevelContext C; MeshKit K;
        Material kerbR, kerbW, paint, water, signMat07, signMat239, signEmb, banner, bannerSector, tunnelLight;
        int shortcutI = -1, rejoinI = -1, gapI = -1; Vector3 kicker, kickDir;
        readonly Dictionary<long, List<int>> grid = new();

        struct T { public Vector3 p; public string f; public T(float x, float z, float y, string f) { p = new Vector3(x, y, z); this.f = f; } }
        static readonly T[] CP = {
            new T(0f, -120f, 40f, ""), new T(0f, -20f, 40f, ""), new T(0f, 80f, 40f, "P"), new T(0f, 170f, 41f, ""), new T(30f, 250f, 43f, ""), new T(100f, 290f, 46f, ""), new T(170f, 290f, 49f, ""),
            new T(250f, 292f, 52f, ""), new T(291f, 309f, 55.4f, ""), new T(308f, 350f, 58.8f, ""), new T(291f, 391f, 62.2f, ""), new T(250f, 408f, 65.6f, ""), new T(209f, 391f, 69f, ""), new T(192f, 350f, 72.4f, ""), new T(209f, 309f, 75.8f, ""), new T(250f, 292f, 79.2f, ""),
            new T(310f, 292f, 82f, ""), new T(380f, 292f, 82f, "P"), new T(440f, 292f, 82f, ""), new T(470f, 292f, 83.2f, "G"), new T(500f, 292f, 77f, ""), new T(560f, 300f, 73f, ""),
            new T(620f, 340f, 67f, ""), new T(650f, 410f, 60f, ""), new T(650f, 480f, 54f, "T"), new T(640f, 560f, 50f, "T"), new T(610f, 640f, 47f, "T"), new T(560f, 690f, 45f, ""),
            new T(490f, 700f, 44f, ""), new T(430f, 670f, 43f, ""), new T(370f, 700f, 42f, ""), new T(300f, 700f, 42f, "P"), new T(185f, 700f, 44f, "S"),
            new T(165f, 735f, 42f, ""), new T(145f, 785f, 38f, ""), new T(115f, 805f, 34f, ""), new T(88f, 785f, 30f, ""), new T(80f, 745f, 27f, ""), new T(72f, 708f, 25f, ""), new T(20f, 700f, 25f, "R"),
            new T(-70f, 690f, 26f, ""), new T(-150f, 650f, 27f, ""), new T(-185f, 560f, 28f, ""), new T(-180f, 420f, 29f, "P"), new T(-170f, 280f, 30f, ""), new T(-160f, 140f, 32f, ""),
            new T(-150f, 10f, 33f, ""), new T(-130f, -100f, 35f, ""), new T(-90f, -170f, 37f, ""), new T(-35f, -190f, 39f, ""),
        };
        const float W = 16, STEP = 2;

        public override bool Gap(AirInfo a, Vector3 land)
        {
            if (gapI < 0) return false;
            var g = track.p[gapI]; return (a.start - g).magnitude < 30 && land.x > g.x + 20 && Mathf.Abs(land.z - g.z) < 20;
        }

        public override string Special(AirInfo a, Vector3 land)
        {
            if (shortcutI < 0 || rejoinI < 0 || (a.start - kicker).magnitude > 30) return null;
            for (int k = -40; k <= 60; k += 4) { var p = track.p[track.Wrap(rejoinI + k)]; if ((land - p).magnitude < 16) return "shortcut"; }
            return null;
        }

        // ================================================================ build
        public override void Build(LevelContext c)
        {
            C = c; K = c.kit; K.chunkSize = 220; c.extent = 1100;
            kerbR = Lib.Surf(null, 1, new Color(.72f, .12f, .1f), .6f, 0, false, 0); kerbR.name = "KerbRed";
            kerbW = Lib.Surf(null, 1, new Color(.9f, .88f, .84f), .6f, 0, false, 0); kerbW.name = "KerbWhite";
            paint = Lib.Surf(null, 1, new Color(.92f, .9f, .85f), .55f, 0, false, 0); paint.name = "Paint";
            water = Lib.Surf(null, 1, new Color(.1f, .085f, .09f), .08f, .2f, false, 0); water.name = "Water";
            signMat07 = SignMat("sign_07", 1.1f); signMat239 = SignMat("sign_239", 1.1f); signEmb = SignMat("sign_emblem", .9f); banner = SignMat("banner_voidline", 1.4f); bannerSector = SignMat("banner_sector", 1.2f);
            Sample(); Index();
            Ribbon();
            Tunnel(); Pylons(); Gantries(); Shortcut(); Bridges(); Towers(); Mega(); Planting(); Floor();
            var (sp, yaw) = track.Spawn(track.cps[0], 8); c.spawn = sp; c.spawnYaw = yaw;
        }
        static Material SignMat(string tex, float glow)
        {
            var m = new Material(Lib.Emissive) { name = tex }; m.SetTexture("_BaseMap", Lib.Tex(tex)); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Intensity", glow); m.SetFloat("_FarDim", .35f); return m;
        }

        // centripetal Catmull–Rom through the control points (closed), resampled every 2 m with a banked frame
        void Sample()
        {
            track = new Track(); var raw = new List<Vector3>(); var rf = new List<string>(); int n = CP.Length;
            for (int i = 0; i < n; i++)
            {
                Vector3 p0 = CP[(i - 1 + n) % n].p, p1 = CP[i].p, p2 = CP[(i + 1) % n].p, p3 = CP[(i + 2) % n].p;
                for (int k = 0; k < 40; k++) { raw.Add(CatRom(p0, p1, p2, p3, k / 40f)); rf.Add(CP[i].f); }
            }
            // arc-length resample
            float acc = 0, next = 0; int marks = 0, lastCi = -1;
            for (int i = 0; i < raw.Count; i++)
            {
                var a = raw[i]; var b = raw[(i + 1) % raw.Count]; float L = Vector3.Distance(a, b);
                while (next <= acc + L)
                {
                    float f = (next - acc) / Mathf.Max(1e-4f, L); var pp = Vector3.Lerp(a, b, f);
                    track.p.Add(pp); track.s.Add(next); track.w.Add(W);
                    string fl = rf[i]; byte flag = 0; if (fl.Contains("G")) flag |= 1; if (fl.Contains("T")) flag |= 2; track.flag.Add(flag);
                    // first sample at (or just past) each control point carries its markers
                    int ci = i / 40; if (ci != lastCi) { lastCi = ci; if (fl.Contains("S") && shortcutI < 0) shortcutI = track.p.Count - 1; if (fl.Contains("R") && rejoinI < 0) rejoinI = track.p.Count - 1; if (fl.Contains("G") && gapI < 0) gapI = track.p.Count - 1; if (fl.Contains("P")) padAt.Add(track.p.Count - 1); }
                    next += STEP; marks++;
                }
                acc += L;
            }
            track.length = acc; int N = track.Count;
            // frames + automatic banking from turn rate
            var head = new float[N];
            for (int i = 0; i < N; i++) { var d = track.p[(i + 1) % N] - track.p[(i - 1 + N) % N]; track.t.Add(d.normalized); head[i] = Mathf.Atan2(d.x, d.z); }
            var bank = new float[N];
            for (int i = 0; i < N; i++)
            {
                float dh = Mathf.DeltaAngle(head[(i - 6 + N) % N] * Mathf.Rad2Deg, head[(i + 6) % N] * Mathf.Rad2Deg) * Mathf.Deg2Rad / (12 * STEP);
                bank[i] = Mathf.Clamp(dh * 620, -13, 13);   // degrees; right turns bank right edge down
            }
            for (int pass = 0; pass < 3; pass++) { var b2 = (float[])bank.Clone(); for (int i = 0; i < N; i++) bank[i] = (b2[(i - 2 + N) % N] + b2[(i - 1 + N) % N] + b2[i] + b2[(i + 1) % N] + b2[(i + 2) % N]) / 5; }
            for (int i = 0; i < N; i++)
            {
                var t = track.t[i]; var right = Vector3.Cross(Vector3.up, t).normalized; var up = Vector3.Cross(t, right).normalized;
                var q = Quaternion.AngleAxis(-bank[i], t); track.r.Add(q * right); track.u.Add(q * up);
            }
            // checkpoints: ten, evenly spaced along the part of the lap every racer drives (not in the gap or the bypassed detour)
            var ok = new List<int>(); for (int i = 0; i < N; i++) if (i == 0 || !Skip(i)) ok.Add(i);
            for (int k = 0; k < 10; k++) track.cps.Add(ok[Mathf.RoundToInt(k * ok.Count / 10f) % ok.Count]);
        }
        readonly List<int> padAt = new();
        bool Skip(int i) => (track.flag[i] & 1) != 0 || (shortcutI >= 0 && rejoinI > shortcutI && i > shortcutI - 10 && i < rejoinI + 10) || (gapI >= 0 && Mathf.Abs(i - gapI) < 25);
        static Vector3 CatRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t0 = 0, t1 = t0 + Mathf.Sqrt(Vector3.Distance(p0, p1)), t2 = t1 + Mathf.Sqrt(Vector3.Distance(p1, p2)), t3 = t2 + Mathf.Sqrt(Vector3.Distance(p2, p3));
            if (t1 - t0 < 1e-4f) t1 = t0 + 1e-4f; if (t2 - t1 < 1e-4f) t2 = t1 + 1e-4f; if (t3 - t2 < 1e-4f) t3 = t2 + 1e-4f;
            float tt = Mathf.Lerp(t1, t2, t);
            var A1 = (t1 - tt) / (t1 - t0) * p0 + (tt - t0) / (t1 - t0) * p1; var A2 = (t2 - tt) / (t2 - t1) * p1 + (tt - t1) / (t2 - t1) * p2; var A3 = (t3 - tt) / (t3 - t2) * p2 + (tt - t2) / (t3 - t2) * p3;
            var B1 = (t2 - tt) / (t2 - t0) * A1 + (tt - t0) / (t2 - t0) * A2; var B2 = (t3 - tt) / (t3 - t1) * A2 + (tt - t1) / (t3 - t1) * A3;
            return (t2 - tt) / (t2 - t1) * B1 + (tt - t1) / (t2 - t1) * B2;
        }
        // 2D spatial hash of samples (20 m cells) for clearance queries
        void Index() { for (int i = 0; i < track.Count; i++) { long k = Key(track.p[i].x, track.p[i].z); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<int>(); l.Add(i); } }
        static long Key(float x, float z) => ((long)Mathf.FloorToInt(x / 20f) << 32) ^ (uint)Mathf.FloorToInt(z / 20f);
        /// <summary>Horizontal distance to the nearest track sample (optionally only samples below a height).</summary>
        float Clear(float x, float z, float below = 1e9f, int ignoreNear = -1)
        {
            float best = 1e9f; int cx = Mathf.FloorToInt(x / 20f), cz = Mathf.FloorToInt(z / 20f);
            for (int a = -3; a <= 3; a++) for (int b = -3; b <= 3; b++)
                if (grid.TryGetValue(((long)(cx + a) << 32) ^ (uint)(cz + b), out var l))
                    foreach (var i in l)
                    {
                        if (track.p[i].y > below) continue; if (ignoreNear >= 0 && Mathf.Abs(i - ignoreNear) < 12) continue;
                        float d = new Vector2(track.p[i].x - x, track.p[i].z - z).magnitude; if (d < best) best = d;
                    }
            return best;
        }

        /// <summary>Is any track sample within <paramref name="rad"/> metres horizontally and between two heights?</summary>
        bool Busy(float x, float z, float y0, float y1, float rad)
        {
            int cx = Mathf.FloorToInt(x / 20f), cz = Mathf.FloorToInt(z / 20f);
            for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++)
                if (grid.TryGetValue(((long)(cx + a) << 32) ^ (uint)(cz + b), out var l))
                    foreach (var i in l) { var q = track.p[i]; if (q.y > y0 && q.y < y1 && new Vector2(q.x - x, q.z - z).magnitude < rad) return true; }
            return false;
        }

        // ================================================================ the road ribbon
        void Ribbon()
        {
            int N = track.Count; var colV = new List<Vector3>(); var colT = new List<int>(); int chunkStart = 0;
            void ColQuad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d) { int j = colV.Count; colV.Add(a); colV.Add(b); colV.Add(cc); colV.Add(d); colT.AddRange(new[] { j, j + 2, j + 1, j, j + 3, j + 2, j, j + 1, j + 2, j, j + 2, j + 3 }); }
            void Flush(int upTo)
            {
                if (colT.Count == 0) return;
                var go = new GameObject("track"); go.transform.SetParent(K.colliders, false);
                var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(colV); m.SetTriangles(colT, 0); m.RecalculateNormals();
                var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = m; mc.sharedMaterial = K.worldPhys;
                var st = go.AddComponent<SurfaceTag>(); st.tagName = "track"; st.safe = true;
                colV.Clear(); colT.Clear(); chunkStart = upTo;
            }
            for (int i = 0; i < N; i++)
            {
                int j = (i + 1) % N;
                if ((track.flag[i] & 1) != 0) { if (i > chunkStart + 30) Flush(i); continue; }   // the gap
                Vector3 p0 = track.p[i], p1 = track.p[j], r0 = track.r[i], r1 = track.r[j], u0 = track.u[i], u1 = track.u[j];
                float hw = W / 2, s0 = track.s[i], s1 = s0 + STEP;
                // road surface
                K.RawQuad(Lib.Asphalt, p0 - r0 * hw, p0 + r0 * hw, p1 + r1 * hw, p1 - r1 * hw, u0, u0, u1, u1, new Vector2(-hw, s0), new Vector2(hw, s0), new Vector2(hw, s1), new Vector2(-hw, s1));
                ColQuad(p0 - r0 * hw, p0 + r0 * hw, p1 + r1 * hw, p1 - r1 * hw);
                // centre dashes, edge lines
                if (((int)(s0 / 4)) % 2 == 0) K.RawQuad(paint, p0 - r0 * .12f + u0 * .02f, p0 + r0 * .12f + u0 * .02f, p1 + r1 * .12f + u1 * .02f, p1 - r1 * .12f + u1 * .02f, u0, u0, u1, u1, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                foreach (var e in new[] { -1f, 1f })
                {
                    var a0 = p0 + r0 * e * (hw - .9f) + u0 * .02f; var a1 = p1 + r1 * e * (hw - .9f) + u1 * .02f;
                    K.RawQuad(paint, a0 - r0 * .1f, a0 + r0 * .1f, a1 + r1 * .1f, a1 - r1 * .1f, u0, u0, u1, u1, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                }
                // kerbs on the inside of tight corners
                float turn = Vector3.Dot(Vector3.Cross(track.t[(i - 4 + N) % N], track.t[(i + 4) % N]), Vector3.up);
                if (Mathf.Abs(turn) > .09f)
                {
                    float sd = turn > 0 ? 1 : -1; var mat = ((int)(s0 / 2)) % 2 == 0 ? kerbR : kerbW;
                    var k0 = p0 + r0 * sd * (hw - .75f) + u0 * .035f; var k1 = p1 + r1 * sd * (hw - .75f) + u1 * .035f;
                    K.RawQuad(mat, k0 - r0 * .75f, k0 + r0 * .75f, k1 + r1 * .75f, k1 - r1 * .75f, u0, u0, u1, u1, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                }
                // parapets (open on the left at the shortcut lip), deck body, underside, LED strip
                foreach (var sd in new[] { -1f, 1f })
                {
                    bool open = sd < 0 && shortcutI >= 0 && i > shortcutI - 4 && i < shortcutI + 22;
                    Vector3 e0 = p0 + r0 * sd * hw, e1 = p1 + r1 * sd * hw, o0 = e0 + r0 * sd * .7f, o1 = e1 + r1 * sd * .7f;
                    if (!open)
                    {
                        Vector3 t0 = e0 + u0 * 1.05f, t1 = e1 + u1 * 1.05f, tt0 = o0 + u0 * .9f, tt1 = o1 + u1 * .9f;
                        K.RawQuad(Lib.Concrete, e0, e1, t1, t0, -r0 * sd, -r1 * sd, -r1 * sd, -r0 * sd, new Vector2(s0, 0), new Vector2(s1, 0), new Vector2(s1, 1.05f), new Vector2(s0, 1.05f));
                        K.RawQuad(Lib.ConcreteWarm, t0, t1, tt1, tt0, u0 + r0 * sd * .5f, u1 + r1 * sd * .5f, u1 + r1 * sd * .5f, u0 + r0 * sd * .5f, new Vector2(s0, 0), new Vector2(s1, 0), new Vector2(s1, .7f), new Vector2(s0, .7f));  // chamfered cap
                        K.RawQuad(Lib.ConcreteWarm, o0 + u0 * .9f, o1 + u1 * .9f, o1 - u1 * 1.6f, o0 - u0 * 1.6f, r0 * sd, r1 * sd, r1 * sd, r0 * sd, new Vector2(s0, .9f), new Vector2(s1, .9f), new Vector2(s1, -1.6f), new Vector2(s0, -1.6f));
                        ColQuad(e0, e1, t1, t0); ColQuad(t0, t1, tt1, tt0);
                        if (((int)(s0 / 2)) % 2 == 0) K.RawQuad(Lib.LedWarm, e0 + u0 * .12f - r0 * sd * .02f, e1 + u1 * .12f - r1 * sd * .02f, e1 + u1 * .2f - r1 * sd * .02f, e0 + u0 * .2f - r0 * sd * .02f, -r0 * sd, -r1 * sd, -r1 * sd, -r0 * sd, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    }
                    else K.RawQuad(Lib.ConcreteWarm, e0, e1, e1 - u1 * 1.6f, e0 - u0 * 1.6f, r0 * sd, r1 * sd, r1 * sd, r0 * sd, new Vector2(s0, 0), new Vector2(s1, 0), new Vector2(s1, -1.6f), new Vector2(s0, -1.6f));
                }
                // underside: a narrower soffit so the deck reads chamfered from below
                Vector3 b0 = p0 - u0 * 1.6f, b1 = p1 - u1 * 1.6f;
                K.RawQuad(Lib.Dark, b0 - r0 * (hw - 1), b1 - r1 * (hw - 1), b1 + r1 * (hw - 1), b0 + r0 * (hw - 1), -u0, -u1, -u1, -u0, Vector2.zero, Vector2.right, Vector2.one, Vector2.up, .7f);
                foreach (var sd in new[] { -1f, 1f })
                    K.RawQuad(Lib.Concrete, p0 + r0 * sd * (hw + .7f) - u0 * 1.6f, p1 + r1 * sd * (hw + .7f) - u1 * 1.6f, b1 + r1 * sd * (hw - 1), b0 + r0 * sd * (hw - 1), (r0 * sd - u0).normalized, (r1 * sd - u1).normalized, (r1 * sd - u1).normalized, (r0 * sd - u0).normalized, new Vector2(s0, 0), new Vector2(s1, 0), new Vector2(s1, 1), new Vector2(s0, 1), .8f);
                // gap ends: a clean vertical face where the deck stops
                if ((track.flag[j] & 1) != 0 || (track.flag[(i - 1 + N) % N] & 1) != 0)
                {
                    var pe = (track.flag[j] & 1) != 0 ? p1 : p0; var re = (track.flag[j] & 1) != 0 ? r1 : r0; var ue = (track.flag[j] & 1) != 0 ? u1 : u0; var te = track.t[i] * ((track.flag[j] & 1) != 0 ? 1 : -1);
                    K.RawQuad(Lib.ConcreteWarm, pe - re * (hw + .7f), pe + re * (hw + .7f), pe + re * (hw + .7f) - ue * 1.6f, pe - re * (hw + .7f) - ue * 1.6f, te, te, te, te, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    K.Strip(pe - re * hw + ue * .03f, pe + re * hw + ue * .03f, ue, .5f, .02f, Lib.LedVolt);
                }
                if (i - chunkStart >= 30) Flush(i + 1);
            }
            Flush(N);
            // boost pads on flat sections
            foreach (var i in padAt) { var (pp, yaw) = track.Spawn(i); C.AddPad(track.p[i] + track.u[i] * .02f, track.t[i], 40); }
            // a ring over the rooftop gap
            if (gapI >= 0) { int g = Mathf.Min(track.Count - 1, gapI + 18); C.AddRing(track.p[g] + Vector3.up * 7, track.t[g], 6.5f); }
        }

        // ================================================================ tunnel through the megastructure's base
        void Tunnel()
        {
            int N = track.Count; int first = -1, last = -1;
            for (int i = 0; i < N; i++) if ((track.flag[i] & 2) != 0) { if (first < 0) first = i; last = i; }
            if (first < 0) return;
            var colV = new List<Vector3>(); var colT = new List<int>();
            for (int i = first; i < last; i++)
            {
                Vector3 p0 = track.p[i], p1 = track.p[i + 1], r0 = track.r[i], r1 = track.r[i + 1], u0 = track.u[i], u1 = track.u[i + 1]; float hw = W / 2 + .7f, s0 = track.s[i];
                foreach (var sd in new[] { -1f, 1f })
                {
                    Vector3 a0 = p0 + r0 * sd * hw + u0 * .9f, a1 = p1 + r1 * sd * hw + u1 * .9f;
                    K.RawQuad(Lib.Concrete, a0, a1, a1 + u1 * 7, a0 + u0 * 7, -r0 * sd, -r1 * sd, -r1 * sd, -r0 * sd, new Vector2(s0, 0), new Vector2(s0 + 2, 0), new Vector2(s0 + 2, 7), new Vector2(s0, 7), .8f);
                    int j = colV.Count; colV.AddRange(new[] { a0, a1, a1 + u1 * 7, a0 + u0 * 7 }); colT.AddRange(new[] { j, j + 1, j + 2, j, j + 2, j + 3, j, j + 2, j + 1, j, j + 3, j + 2 });
                    // ribbed walls: a pilaster every 8 m
                    if (((int)(s0 / 2)) % 4 == 0) K.Box(p0 + r0 * sd * (hw - .25f) + u0 * 4.4f, new Vector3(.5f, 3.6f, .7f), Quaternion.LookRotation(track.t[i], u0), Lib.ConcreteWarm);
                }
                Vector3 c0 = p0 - r0 * hw + u0 * 7.9f, c1 = p1 - r1 * hw + u1 * 7.9f, d0 = p0 + r0 * hw + u0 * 7.9f, d1 = p1 + r1 * hw + u1 * 7.9f;
                K.RawQuad(Lib.Dark, c0, c1, d1, d0, -u0, -u1, -u1, -u0, Vector2.zero, Vector2.right, Vector2.one, Vector2.up, .6f);
                { int j = colV.Count; colV.AddRange(new[] { c0, c1, d1, d0 }); colT.AddRange(new[] { j, j + 1, j + 2, j, j + 2, j + 3, j, j + 2, j + 1, j, j + 3, j + 2 }); }
                if (((int)(s0 / 2)) % 3 == 0) K.Strip(p0 + u0 * 7.85f - r0 * 5, p0 + u0 * 7.85f + r0 * 5, -u0, .5f, .05f, Lib.LedWarm);
            }
            var go = new GameObject("tunnel"); go.transform.SetParent(K.colliders, false);
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(colV); m.SetTriangles(colT, 0); m.RecalculateNormals();
            go.AddComponent<MeshCollider>().sharedMesh = m; go.AddComponent<SurfaceTag>().tagName = "track";
            // the megastructure's base masses around the bore: stepped blocks above and either side
            for (int i = first; i <= last; i += 14)
            {
                var p = track.p[i]; var q = Quaternion.LookRotation(new Vector3(track.t[i].x, 0, track.t[i].z), Vector3.up);
                K.ChamferBox(p + Vector3.up * 30, new Vector3(22, 21.5f, 16), q, 1.2f, Lib.FacadeDark, Lib.Moss, facade: new FacadeParams(4, 3.4f, i, 1));
                foreach (var sd in new[] { -1f, 1f }) K.ChamferBox(p + q * new Vector3(sd * 22, 0, 0) + Vector3.up * 2, new Vector3(12, 46, 16), q, 1.2f, Lib.FacadeDark, Lib.Moss, facade: new FacadeParams(4, 3.4f, i + sd, 1));
                for (int k = 0; k < 14; k++) C.veg.Add(Vegetation.Kind.Vine, p + q * new Vector3(C.R(-20, 20), 0, -16.6f) + Vector3.up * C.R(12, 50), 1, q.eulerAngles.y + 180, new Vector3(C.R(1.4f, 2.6f), C.R(4, 18), 1.4f));
            }
            // portals with the line's banner
            foreach (var i in new[] { first, last })
            {
                var p = track.p[i]; var t = track.t[i] * (i == first ? 1 : -1); var r = Vector3.Cross(Vector3.up, t).normalized;
                var c = p + Vector3.up * 10.5f - t * .4f; var q = Quaternion.LookRotation(-t);
                K.QuadUV(banner, c - r * 11 - Vector3.up * 1.4f, c + r * 11 - Vector3.up * 1.4f, c + r * 11 + Vector3.up * 1.4f, c - r * 11 + Vector3.up * 1.4f, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            }
        }

        // ================================================================ supports
        void Pylons()
        {
            int N = track.Count;
            for (int i = 0; i < N; i += 17)
            {
                if ((track.flag[i] & 3) != 0) continue; var p = track.p[i]; if (p.y < 8) continue;
                // never through another stretch of track below
                if (Clear(p.x, p.z, p.y - 4, i) < W / 2 + 5) continue;
                var q = Quaternion.LookRotation(new Vector3(track.t[i].x, 0, track.t[i].z), Vector3.up); float top = p.y - 1.6f;
                K.ChamferBox(new Vector3(p.x, (top - 6) / 2, p.z), new Vector3(2.2f, (top + 6) / 2, 1.6f), q, .35f, Lib.Concrete, null, "pillar", false);
                K.ChamferBox(new Vector3(p.x, top - .9f, p.z), new Vector3(W / 2 - 1, .9f, 2.2f), q, .3f, Lib.ConcreteWarm);
                if (C.R() < .5f) for (int k = 0; k < 4; k++) C.veg.Add(Vegetation.Kind.Vine, new Vector3(p.x, top - 1.8f, p.z) + q * new Vector3(C.R(-6, 6), 0, 2.4f), 1, q.eulerAngles.y, new Vector3(C.R(1.2f, 2), C.R(3, 14), 1.3f));
            }
        }
        void Gantries()
        {
            for (int k = 0; k < track.cps.Count; k++)
            {
                int i = track.cps[k]; var p = track.p[i]; var t = track.t[i]; var r = track.r[i]; var u = track.u[i]; float hw = W / 2 + 1.2f;
                var q = Quaternion.LookRotation(t, u);
                foreach (var sd in new[] { -1f, 1f }) K.ChamferBox(p + r * sd * hw + u * 4.5f, new Vector3(.45f, 4.5f, .45f), q, .12f, Lib.Dark, null, "pole", false);
                K.ChamferBox(p + u * 9.3f, new Vector3(hw + .45f, .55f, .4f), q, .12f, Lib.Dark);
                K.Strip(p + u * 8.72f - r * hw, p + u * 8.72f + r * hw, -u, .25f, .04f, k == 0 ? Lib.LedVolt : Lib.LedWhite);
                if (k == 0)
                {   // start / finish: the banner on both faces and a chequer band across the road
                    foreach (var f in new[] { 1f, -1f })
                    {
                        var c = p + u * 11.2f - t * f * .45f; var rr = r * f;
                        K.QuadUV(banner, c - rr * hw - u * 1.3f, c + rr * hw - u * 1.3f, c + rr * hw + u * 1.3f, c - rr * hw + u * 1.3f, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
                    }
                    K.ChamferBox(p + u * 11.2f, new Vector3(hw, 1.35f, .4f), q, .1f, Lib.Dark);
                    for (int a = 0; a < 16; a++) for (int b = 0; b < 2; b++)
                    {
                        var c = p + r * (-W / 2 + (a + .5f) * W / 16) + t * (b - .5f) + u * .03f;
                        if ((a + b) % 2 == 0) K.RawQuad(paint, c - r * .5f - t * .5f, c + r * .5f - t * .5f, c + r * .5f + t * .5f, c - r * .5f + t * .5f, u, u, u, u, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    }
                }
            }
        }
        void Shortcut()
        {
            if (shortcutI < 0) return;
            var p = track.p[shortcutI]; var t = new Vector3(track.t[shortcutI].x, 0, track.t[shortcutI].z).normalized; var r = Vector3.Cross(Vector3.up, t).normalized;
            float yaw = Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg;
            // the kicker sits straight ahead, off the left edge where the road starts to bend away right
            // aim the kicker at the straight westward run after the detour rejoins (≈110–170 m away, 19 m lower)
            var target = new Vector3(-10, 0, 697); var aim = new Vector3(target.x - p.x, 0, target.z - p.z).normalized; kickDir = aim;
            float ay = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
            var basePos = p + t * 8 - r * 4.5f + Vector3.up * .03f; kicker = basePos;
            K.Prism(CityLevel.Curve(24, 22, 8), 9, basePos, ay, Lib.Asphalt, Lib.ConcreteWarm, "shortcut");
            var ar = Vector3.Cross(Vector3.up, aim).normalized;
            K.Strip(basePos + aim * 8.95f + Vector3.up * 1.76f - ar * 4.4f, basePos + aim * 8.95f + Vector3.up * 1.76f + ar * 4.4f, Vector3.up, .4f, .03f, Lib.LedVolt);
            C.AddPad(basePos - aim * 26 + Vector3.up * .02f, aim, 47);
            C.AddRing(basePos + aim * 57 + Vector3.up * 13, aim, 6.5f);
            C.Sign(p - t * 30 - r * (W / 2 + 1.6f), -r, 3, "JUMP", 0, true);
        }

        // ================================================================ city
        void Bridges()
        {
            // high footbridges and service decks crossing the line: layering overhead, vines hanging into view
            int N = track.Count;
            foreach (var frac in new[] { .035f, .2f, .52f, .7f, .86f })
            {
                int i = Mathf.RoundToInt(frac * N) % N; if (Skip(i) || (track.flag[i] & 2) != 0) continue;
                var p = track.p[i]; var t = new Vector3(track.t[i].x, 0, track.t[i].z).normalized; var r = Vector3.Cross(Vector3.up, t).normalized;
                float y = p.y + C.R(11, 16), L = 150, w = C.R(7, 12); var q = Quaternion.LookRotation(r);
                bool blocked = false;
                for (float a = -L / 2; a < L / 2 && !blocked; a += 5) { var c = p + r * a; if (Busy(c.x, c.z, y - 9, y + 9, 14)) blocked = true; }
                if (blocked) continue;
                for (float a = -L / 2; a < L / 2; a += 10)
                {
                    var c = p + r * (a + 5); c.y = y;
                    K.Box(c, new Vector3(w / 2, .6f, 5.05f), q, Lib.Concrete, Lib.Asphalt, Lib.Dark);
                    foreach (var sd in new[] { -1f, 1f }) K.ChamferBox(c + t * sd * (w / 2 - .25f) + Vector3.up * 1.1f, new Vector3(.25f, .55f, 5.02f), q, .08f, Lib.ConcreteWarm);
                    K.Strip(c - t * (w / 2 - .4f) + r * -5 + Vector3.down * .62f, c - t * (w / 2 - .4f) + r * 5 + Vector3.down * .62f, Vector3.down, .2f, .03f, Lib.LedWarm);
                    for (int k = 0; k < 3; k++) if (C.R() < .7f) C.veg.Add(Vegetation.Kind.Vine, c + t * C.R(-w / 2, w / 2) + r * C.R(-5, 5) + Vector3.down * .6f, 1, -1, new Vector3(C.R(1.2f, 2.4f), C.R(2, 9), 1.3f));
                    if (Mathf.Abs(a) > 25 && ((int)(a / 10)) % 3 == 0 && Clear(c.x, c.z) > W / 2 + 6) K.ChamferBox(new Vector3(c.x, (y - 1.2f - 6) / 2, c.z), new Vector3(1.6f, (y + 4.8f) / 2, 1.6f), q, .25f, Lib.Concrete, null, "pillar", false);
                }
                // a sign on the bridge fascia, facing the driver
                var fc = p + Vector3.up * (y - p.y - .2f) - t * (w / 2 + .05f);
                K.QuadUV(bannerSector, fc + r * 12 - Vector3.up * 1.2f, fc - r * 12 - Vector3.up * 1.2f, fc - r * 12 + Vector3.up * .9f, fc + r * 12 + Vector3.up * .9f, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            }
        }

        void Towers()
        {
            // the helix wraps one tower; everything else is placed where it clears the line
            Tower(new Vector3(250, 0, 350), 44, 44, 128, 0, true);
            var rnd = C.rng;
            for (float x = -420; x <= 860; x += 58) for (float z = -400; z <= 1000; z += 58)
            {
                float px = x + C.R(-18, 18), pz = z + C.R(-18, 18); float w = C.R(16, 28), d = C.R(14, 24);
                float clear = Clear(px, pz); float need = Mathf.Sqrt(w * w + d * d) / 2 + W / 2 + 7;
                if (clear < need) continue;
                if (new Vector2(px - 250, pz - 350).magnitude < 60) continue;
                bool near = clear < 120; if (!near && C.R() < .35f) continue;
                float h = near ? C.R(55, 135) : C.R(80, 210);
                Tower(new Vector3(px, 0, pz), w, d, h, C.R(-.4f, .4f) + (C.R() < .5f ? 0 : 90), near);
            }
        }
        void Tower(Vector3 b, float w, float d, float h, float yawDeg, bool detail)
        {
            var q = Quaternion.Euler(0, yawDeg, 0); float seed = C.R(0, 99);
            float z = -4; int tiers = h > 110 ? 3 : h > 70 ? 2 : 1; float tw = w, td = d; var mat = C.R() < .3f ? Lib.FacadeDark : Lib.Facade;
            for (int k = 0; k < tiers; k++)
            {
                float th = k == tiers - 1 ? h - z : (h - z) * (k == 0 ? .55f : .55f);
                var c = b + Vector3.up * (z + th / 2);
                K.ChamferBox(c, new Vector3(tw / 2 - .5f, th / 2, td / 2 - .5f), q, .9f, mat, Lib.Moss, "wall", false, new FacadeParams(3.6f, 3.4f, seed + k, 1));
                // floor bands (slab + spandrel) and a heavier cornice every sixth floor
                int floors = Mathf.FloorToInt(th / 3.4f);
                for (int f = 1; f <= floors; f++)
                {
                    float y = z + f * 3.4f; if (y < 4) continue;
                    bool corn = f % 6 == 0; if (!detail && !corn) continue;
                    K.Box(b + Vector3.up * (y - .55f), new Vector3(tw / 2 + (corn ? .7f : .3f), corn ? .6f : .5f, td / 2 + (corn ? .7f : .3f)), q, corn ? Lib.ConcreteWarm : Lib.Concrete, Lib.Moss);
                    if (detail && C.R() < .05f) K.Box(b + q * new Vector3(C.R(-tw / 3, tw / 3), y + 1.6f, (C.R() < .5f ? -1 : 1) * (td / 2 + .75f)), new Vector3(C.R(1.6f, 3), .12f, .9f), q, Lib.ConcreteWarm);
                }
                if (detail)
                {
                    // fins on the long faces, Kowloon add-ons clinging to the walls
                    int bays = Mathf.Max(2, Mathf.RoundToInt(tw / 7.2f));
                    for (int f = 0; f <= bays; f++) foreach (var sd in new[] { -1f, 1f }) K.Box(b + q * new Vector3(-tw / 2 + f * tw / bays, z + th / 2, sd * (td / 2 + .15f)), new Vector3(.18f, th / 2, .3f), q, Lib.Concrete);
                    for (int a = 0; a < th / 14; a++) if (C.R() < .5f)
                    {
                        float yy = z + C.R(4, th); float sd = C.R() < .5f ? -1 : 1; float bw = C.R(3, 7), bh = C.R(3, 6.8f), bd = C.R(1.5f, 3);
                        var pc = b + q * new Vector3(C.R(-tw / 2.6f, tw / 2.6f), yy, sd * (td / 2 + bd / 2)); K.ChamferBox(pc, new Vector3(bw / 2, bh / 2, bd / 2), q, .15f, C.R() < .5f ? Lib.ConcreteWarm : Lib.Concrete, Lib.Moss);
                        if (C.R() < .55f) K.Box(pc + q * new Vector3(0, 0, sd * (bd / 2 + .02f)), new Vector3(bw * .3f, bh * .2f, .02f), q, Lib.LedWarm);
                    }
                    // vines from the bands
                    int vn = Mathf.RoundToInt((tw + td) * th / 120f);
                    for (int a = 0; a < vn; a++)
                    {
                        int side = C.rng.Next(4); float t = C.R(-.5f, .5f);
                        var off = side == 0 ? new Vector3(t * tw, 0, -td / 2 - .8f) : side == 1 ? new Vector3(t * tw, 0, td / 2 + .8f) : side == 2 ? new Vector3(-tw / 2 - .8f, 0, t * td) : new Vector3(tw / 2 + .8f, 0, t * td);
                        float yy = z + Mathf.Floor(C.R(1, th / 3.4f)) * 3.4f - .9f; if (yy < 6) continue;
                        C.veg.Add(Vegetation.Kind.Vine, b + q * off + Vector3.up * yy, 1, yawDeg + (side == 0 ? 180 : side == 1 ? 0 : side == 2 ? 270 : 90), new Vector3(C.R(1.4f, 2.6f), C.R(3, 16), 1.4f));
                    }
                }
                z += th; tw *= .8f; td *= .8f;
            }
            // roof kit: tanks, plant, antennas with red beacons; a blossom tree on some
            var top = b + Vector3.up * h;
            K.ChamferBox(top + Vector3.up * .6f, new Vector3(tw / 2 / .8f * .9f, .6f, td / 2 / .8f * .9f), q, .3f, Lib.ConcreteWarm, Lib.Moss);
            for (int k = 0; k < C.rng.Next(1, 3); k++) { var pc = top + q * new Vector3(C.R(-tw / 3, tw / 3), 0, C.R(-td / 3, td / 3)); K.Cylinder(pc + Vector3.up * 1.2f, 2.2f, pc.y + 5.6f, pc.y + 1.2f, 14, Lib.Dark, Lib.Steel); }
            for (int k = 0; k < C.rng.Next(1, 4); k++) { var pc = top + q * new Vector3(C.R(-tw / 2.5f, tw / 2.5f), 0, C.R(-td / 2.5f, td / 2.5f)); float hh = C.R(8, 24); K.Cylinder(pc, .14f, pc.y + hh, pc.y + 1.2f, 6, Lib.Steel, null); K.Box(pc + Vector3.up * (hh + .2f), new Vector3(.3f, .3f, .3f), Quaternion.identity, Lib.LedRed); }
            if (detail && C.R() < .3f) C.veg.Add(Vegetation.Kind.Blossom, top + Vector3.up * 1.2f + q * new Vector3(C.R(-tw / 4, tw / 4), 0, C.R(-td / 4, td / 4)), C.R(.7f, 1.0f));
            // a big sign on track-facing towers
            if (detail && C.R() < .35f)
            {
                var mat2 = C.R() < .4f ? signMat07 : C.R() < .6f ? signMat239 : signEmb; float sh = C.R(14, 22), sw = sh * (mat2 == signEmb ? 1 : .5f);
                int face = C.rng.Next(4); var nrm = q * (face == 0 ? Vector3.back : face == 1 ? Vector3.forward : face == 2 ? Vector3.left : Vector3.right);
                float half = face < 2 ? d / 2 : w / 2; var rr = Vector3.Cross(Vector3.up, nrm).normalized;
                var cc = b + nrm * (half + 1.3f) + Vector3.up * C.R(20, Mathf.Max(24, h * .6f));
                K.QuadUV(mat2, cc + rr * sw / 2 - Vector3.up * sh / 2, cc - rr * sw / 2 - Vector3.up * sh / 2, cc - rr * sw / 2 + Vector3.up * sh / 2, cc + rr * sw / 2 + Vector3.up * sh / 2, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
                K.Box(cc - nrm * .45f, new Vector3(sw / 2 + .2f, sh / 2 + .2f, .25f), Quaternion.LookRotation(nrm), Lib.Dark);
                for (int k = 0; k < 6; k++) C.veg.Add(Vegetation.Kind.Vine, cc + rr * C.R(-sw / 2, sw / 2) + nrm * .3f + Vector3.up * sh / 2, 1, Mathf.Atan2(nrm.x, nrm.z) * Mathf.Rad2Deg, new Vector3(C.R(1.2f, 2.2f), C.R(2, sh * .7f), 1.3f));
            }
        }

        void Mega()
        {
            // the megastructure on the skyline, north beyond the plaza, with a ring road wrapped round its spires
            var m = new Vector3(260, 0, 1250);
            for (int i = 0; i < 16; i++)
            {
                float a = C.R(0, 6.28f), r = C.R(0, 60), hh = C.R(200, 460) * (1 - r / 130); var p = m + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); float ww = C.R(18, 36);
                K.ChamferBox(p + Vector3.up * (hh / 2 - 10), new Vector3(ww / 2, hh / 2 + 10, ww / 2), Quaternion.Euler(0, C.R(0, 90), 0), 2, Lib.FacadeDark, Lib.Dark, facade: new FacadeParams(5, 4, i, 3));
                K.Cylinder(p + Vector3.up * hh, ww * .35f, hh + C.R(40, 90), hh, 4, Lib.Dark, null);
            }
            K.ChamferBox(m + Vector3.up * 270, new Vector3(36, 290, 36), Quaternion.identity, 3, Lib.FacadeDark, Lib.Dark, facade: new FacadeParams(5, 4, 99, 3));
            K.QuadUV(signEmb, m + new Vector3(-30, 310, -36.3f), m + new Vector3(30, 310, -36.3f), m + new Vector3(30, 370, -36.3f), m + new Vector3(-30, 370, -36.3f), new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            Vector3 prev = default;
            for (int i = 0; i <= 64; i++)
            {
                float a = i / 64f * Mathf.PI * 2; var p = m + new Vector3(Mathf.Cos(a) * 190, 250 + Mathf.Sin(a) * 30, Mathf.Sin(a) * 170);
                if (i > 0)
                {
                    var c = (p + prev) / 2; var d = p - prev;
                    K.Box(c, new Vector3(8, 1.2f, d.magnitude / 2 + .2f), Quaternion.LookRotation(d), Lib.ConcreteWarm, Lib.Asphalt, Lib.Dark);
                    K.Strip(c - Quaternion.LookRotation(d) * new Vector3(0, 1.25f, d.magnitude / 2), c + Quaternion.LookRotation(d) * new Vector3(0, -1.25f, d.magnitude / 2), Vector3.down, 2, .1f, Lib.LedWarm);
                    if (i % 6 == 0) K.ChamferBox(new Vector3(c.x, c.y / 2 - 10, c.z), new Vector3(3, c.y / 2 + 10, 3), Quaternion.identity, .5f, Lib.FacadeDark);
                }
                prev = p;
            }
            // a far ring of tall silhouettes closes every horizon
            for (int i = 0; i < 70; i++)
            {
                float a = C.R(0, 6.28f), r = C.R(1150, 1600); var p = new Vector3(220 + Mathf.Cos(a) * r, 0, 300 + Mathf.Sin(a) * r); float hh = C.R(120, 380), ww = C.R(30, 60);
                K.ChamferBox(p + Vector3.up * (hh / 2 - 10), new Vector3(ww / 2, hh / 2 + 10, ww / 2), Quaternion.Euler(0, C.R(0, 90), 0), 2, Lib.FacadeDark, Lib.Dark, facade: new FacadeParams(5, 4, i, 2));
            }
        }

        void Planting()
        {
            // blossom trees and shrubs on small planters just outside the parapets, thicker in the plaza
            int N = track.Count;
            for (int i = 0; i < N; i += 9)
            {
                if ((track.flag[i] & 3) != 0) continue; bool plaza = track.p[i].z > 640 && track.p[i].x > 200 && track.p[i].x < 600;
                if (!plaza && C.R() > .28f) continue;
                float sd = C.R() < .5f ? -1 : 1; var p = track.p[i] + track.r[i] * sd * (W / 2 + 5.5f);
                if (Clear(p.x, p.z, p.y + 3, i) < W / 2 + 2) continue;
                var q = Quaternion.LookRotation(new Vector3(track.t[i].x, 0, track.t[i].z));
                K.ChamferBox(p + Vector3.down * .4f, new Vector3(4.2f, .9f, 4.2f), q, .25f, Lib.ConcreteWarm, Lib.Moss);
                C.veg.Add(C.R() < (plaza ? .75f : .45f) ? Vegetation.Kind.Blossom : Vegetation.Kind.Broadleaf, p + Vector3.up * .5f, C.R(.75f, 1.05f));
                for (int k = 0; k < 3; k++) C.veg.Add(Vegetation.Kind.Shrub, p + new Vector3(C.R(-3, 3), .5f, C.R(-3, 3)), C.R(.6f, 1.1f));
                if (C.R() < .5f) for (int k = 0; k < 4; k++) C.veg.Add(Vegetation.Kind.Vine, track.p[i] + track.r[i] * sd * (W / 2 + .75f) + track.u[i] * .9f + track.t[i] * C.R(-4, 4), 1, -1, new Vector3(C.R(1.2f, 2.2f), C.R(2, 7), 1.3f));
            }
        }

        void Floor()
        {
            // the canyon floor: dark still water far below, hidden in the haze. Touching it resets you to the last gate.
            for (float x = -1400; x < 1900; x += 400) for (float z = -1300; z < 2000; z += 400)
            { K.Region(new Vector3(x + 200, 0, z + 200)); K.Quad(water, new Vector3(x, 0, z), new Vector3(x + 400, 0, z), new Vector3(x + 400, 0, z + 400), new Vector3(x, 0, z + 400), Vector3.up, 1); }
            K.Box(new Vector3(250, -2, 350), new Vector3(1700, 2, 1700), Quaternion.identity, water, tag: "water", safe: false, render: false);
        }
    }
}
