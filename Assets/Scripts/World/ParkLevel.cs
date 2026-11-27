using System.Collections.Generic;
using UnityEngine;

namespace VoidStunts
{
    /// <summary>
    /// HALO PARK — a skatepark for cars, a few decades from now, on a plaza deep in the overgrown dusk city.
    /// Everything with a curve has mag-grip, so at speed you can ride it vertical or upside down:
    ///  · HALO BOWL — a 100 m pink bowl sunk into the plaza, with a kicker island in the middle.
    ///  · THE GUTTER — a 240 m vert half-pipe with decks and roll-ins.
    ///  · THE BARREL — a full pipe on an S-bend.
    ///  · HALO LOOP — a vertical loop with a side-step, on a stage.
    ///  · THE DROP — a tower: climb the ramp, then either the MEGA ramp (roll-in, kicker, 60 m gap, landing, quarter-pipe)
    ///    or the VINE RUN, a winding snake channel all the way down.
    ///  · SPINE, two WALL ARCS, a KICKER LINE and a FUNBOX, all inside a wall of towers dripping with vines and loud with ads.
    /// </summary>
    public class ParkLevel : Level
    {
        public override string Id => "halo";
        public override string Name => "HALO PARK";
        public override string Blurb => "FUTURE SKATEPARK · FREESTYLE";
        public override int Atmosphere => 5; // EMBER
        public override (string, string)[] Goals => new[] {
            ("bowl", "CARVE THE HALO BOWL WALL"), ("loop_top", "COMPLETE THE LOOP"), ("barrel_top", "RIDE THE BARREL CEILING"),
            ("gap", "CLEAR THE MEGA GAP"), ("vert", "RIDE THE GUTTER WALL"), ("double", "LAND A DOUBLE") };

        LevelContext C; MeshKit K;
        const float PLAZA = 330, HOLE = 90;
        readonly List<Vector4> used = new();  // min x, min z, max x, max z — occupied by structures
        Vector3 megaLip; float megaLand0, megaLand1;
        Material paint;

        public override bool Gap(AirInfo a, Vector3 land) => (a.start - megaLip).magnitude < 25 && land.x < megaLand0 && land.x > megaLand1 && Mathf.Abs(land.z - megaLip.z) < 14;

        public override void Build(LevelContext c)
        {
            C = c; K = c.kit; K.chunkSize = 160; c.extent = PLAZA + 4;
            paint = Lib.Surf(null, 1, new Color(.92f, .9f, .85f), .55f, 0, false, 0); paint.name = "Paint";
            Bowl(new Vector3(0, 0, 0));
            Gutter(-200, -150, 90);
            Barrel(new[] { new Vector3(150, 0, -135), new Vector3(146, 0, -80), new Vector3(156, 0, -20), new Vector3(150, 0, 40) });
            Loop(new Vector3(-80, 1.2f, 172));
            DropTower(new Vector3(230, 0, 260));
            Spine(new Vector3(0, 0, 130), 80);
            WallArc(new Vector3(260, 0, -150), 40, 150, 290);
            WallArc(new Vector3(-110, 0, 240), 36, -20, 120);
            KickerLine(); Funbox(new Vector3(0, 0, -282));
            Plaza(); EdgePipe(); Perimeter(); Planting(); Life();
            c.spawn = new Vector3(0, 0, -150); c.spawnYaw = 0;
        }
        void Use(float x0, float z0, float x1, float z1) => used.Add(new Vector4(Mathf.Min(x0, x1), Mathf.Min(z0, z1), Mathf.Max(x0, x1), Mathf.Max(z0, z1)));
        bool Free(float x, float z, float pad)
        {
            if (Mathf.Abs(x) > PLAZA - 9 - pad || Mathf.Abs(z) > PLAZA - 9 - pad) return false;   // the edge quarter-pipe
            foreach (var u in used) if (x > u.x - pad && x < u.z + pad && z > u.y - pad && z < u.w + pad) return false;
            return true;
        }
        static List<Vector2> Arc(Vector2 centre, float r, float a0, float a1, int n)
        { var o = new List<Vector2>(); for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad; o.Add(centre + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * r); } return o; }
        static List<Frame> Line(Vector3 a, Vector3 b, float step = 2)
        {
            var o = new List<Frame>(); var t = (b - a).normalized; var r = Vector3.Cross(Vector3.up, t).normalized; float L = Vector3.Distance(a, b); int n = Mathf.Max(1, Mathf.CeilToInt(L / step));
            for (int i = 0; i <= n; i++) o.Add(new Frame(Vector3.Lerp(a, b, i / (float)n), r, Vector3.up, L * i / n)); return o;
        }
        /// <summary>Closes the end of a swept solid with its cross-section polygon (profile coordinates in the frame).</summary>
        void Cap(Frame f, List<Vector2> poly, Material m, Vector3 outward)
        {
            var tris = MeshKit.Triangulate(poly); K.Region(f.p);
            for (int k = 0; k < tris.Count; k += 3)
            {
                Vector3 P(int i) => f.p + f.r * poly[tris[i]].x + f.u * poly[tris[i]].y;
                K.Tri(m, P(k), P(k + 1), P(k + 2), outward, 1);
            }
        }

        // ================================================================ HALO BOWL
        void Bowl(Vector3 c)
        {
            const float RF = 40, T = 11, V = 3, D = T + V; const int N = 96;
            var F = new List<Frame>();
            for (int i = 0; i < N; i++) { float a = i / (float)N * Mathf.PI * 2; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); F.Add(new Frame(c + d * RF + Vector3.down * D, d, Vector3.up, a * RF)); }
            var floor = new List<Vector2> { new(-RF, 0), new(-RF * .66f, 0), new(-RF * .33f, 0), new(0, 0) };
            var wall = Arc(new Vector2(0, T), T, 0, 90, 10); wall.Add(new Vector2(T, D));
            K.Sweep(F, _ => floor, Lib.Concrete, true, collide: false, uvU: .25f);
            K.Sweep(F, _ => wall, Lib.Pink, true, collide: false, uvU: .5f);
            var all = new List<Vector2>(floor); all.AddRange(wall.GetRange(1, wall.Count - 1));
            K.Sweep(F, _ => all, Lib.Concrete, true, "bowl", true, true, render: false);
            // the plaza deck round the rim, squared off to meet the plaza tiles exactly (frames sit on the square's corners)
            K.Sweep(F, i => { float a = i / (float)N * Mathf.PI * 2; float sq = HOLE / Mathf.Max(Mathf.Abs(Mathf.Cos(a)), Mathf.Abs(Mathf.Sin(a))); return new List<Vector2> { new(T, D), new(sq - RF, D) }; }, Lib.ConcreteWarm, true, "plaza", true, uvU: .3f);
            // coping, an LED ring under the lip, and a kicker island in the middle
            var rim = new List<Vector3>(); var led = new List<Vector3>();
            for (int i = 0; i <= N; i++) { float a = i / (float)N * Mathf.PI * 2; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); rim.Add(c + d * (RF + T - .12f) + Vector3.down * .14f); led.Add(c + d * (RF + T - .05f) + Vector3.down * 1.6f); }
            K.Tube(rim, .16f, 8, Lib.Alu); K.Tube(led, .06f, 4, Lib.LedPink);
            foreach (var yaw in new[] { 0f, 180f }) K.Prism(CityLevel.Curve(14, 24, 7), 8, c + Vector3.down * D + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 4, yaw, Lib.Volt, Lib.ConcreteWarm, "kicker");
            K.ChamferBox(c + Vector3.down * (D - .6f), new Vector3(4, .6f, 3.6f), Quaternion.identity, .3f, Lib.ConcreteWarm, Lib.Volt, "ramp", true);
            C.AddRing(c + Vector3.up * 8, Vector3.right, 7);
            C.Drape(c + new Vector3(-30, -.2f, -RF - T + .6f), c + new Vector3(30, -.2f, -RF - T + .6f), Vector3.forward, .5f, 6, .7f);
            Use(-HOLE, -HOLE, HOLE, HOLE);
        }

        // ================================================================ THE GUTTER (vert half-pipe)
        void Gutter(float x, float z0, float z1)
        {
            const float F2 = 8, T = 9, V = 3, H = T + V, DK = 8;
            var prof = new List<Vector2> { new(-F2 - T - DK, 0), new(-F2 - T - DK, H), new(-F2 - T, H), new(-F2 - T, T) };
            for (int k = 1; k <= 9; k++) { float th = (90 - k * 10) * Mathf.Deg2Rad; prof.Add(new Vector2(-F2 - Mathf.Sin(th) * T, T - Mathf.Cos(th) * T)); }
            prof.Add(new Vector2(F2, 0));
            for (int k = 1; k <= 9; k++) { float th = k * 10 * Mathf.Deg2Rad; prof.Add(new Vector2(F2 + Mathf.Sin(th) * T, T - Mathf.Cos(th) * T)); }
            prof.AddRange(new[] { new Vector2(F2 + T, H), new Vector2(F2 + T + DK, H), new Vector2(F2 + T + DK, 0) });
            var F = Line(new Vector3(x, 0, z0), new Vector3(x, 0, z1));
            K.Sweep(F, _ => prof, Lib.ConcreteWarm, tag: "vert", safe: true, grip: true, uvU: .4f);
            // end caps: the two solid walls in cross-section
            int iL = prof.FindIndex(p => p == new Vector2(-F2, 0)), iR = prof.FindIndex(p => p == new Vector2(F2, 0));
            var left = prof.GetRange(0, iL + 1); var right = prof.GetRange(iR, prof.Count - iR);
            foreach (var (f, o) in new[] { (F[0], Vector3.back), (F[^1], Vector3.forward) }) { Cap(f, left, Lib.Concrete, o); Cap(f, right, Lib.Concrete, o); }
            // volt coping, LED under both lips, roll-in ramps up to the decks at the south end
            foreach (var sd in new[] { -1f, 1f })
            {
                K.Tube(new List<Vector3> { new(x + sd * (F2 + T - .12f), H - .14f, z0), new(x + sd * (F2 + T - .12f), H - .14f, z1) }, .16f, 8, Lib.Alu);
                K.Strip(new Vector3(x + sd * (F2 + T - .03f), H - 1.4f, z0), new Vector3(x + sd * (F2 + T - .03f), H - 1.4f, z1), new Vector3(-sd, 0, 0), .2f, .02f, Lib.LedVolt);
                K.Prism(CityLevel.Straight(60, H, 6), DK, new Vector3(x + sd * (F2 + T + DK / 2), .05f, z0 - 60), 0, Lib.Asphalt, Lib.Concrete, "ramp", false, true);
                C.Drape(new Vector3(x + sd * (F2 + T + DK + .1f), H, z0 + 10), new Vector3(x + sd * (F2 + T + DK + .1f), H, z1 - 10), new Vector3(sd, 0, 0), .55f, H - 1);
            }
            C.AddPad(new Vector3(x, 0, z0 - 40), Vector3.forward, 36);
            for (int k = 0; k < 3; k++) C.AddRing(new Vector3(x + (k % 2 == 0 ? -1 : 1) * 12, H + 6, z0 + 60 + k * 60), Vector3.forward, 5);
            C.Billboard(new Vector3(x - F2 - T - DK - 2, 30, (z0 + z1) / 2), Vector3.right, 30, 3, true);
            K.ChamferBox(new Vector3(x - F2 - T - DK - 2.8f, 15, (z0 + z1) / 2), new Vector3(.6f, 15, .6f), Quaternion.identity, .1f, Lib.Dark, null, "pole", false);
            Use(x - F2 - T - DK - 4, z0 - 62, x + F2 + T + DK + 1, z1 + 1);
        }

        // ================================================================ THE BARREL (full pipe)
        void Barrel(Vector3[] cp)
        {
            const float R = 9; const int NP = 36;
            var tr = new Track { closed = false }; var (pts, _) = TrackLevel.Resample(cp, false);
            for (int i = 0; i < pts.Count; i++) { tr.p.Add(pts[i]); tr.s.Add(i * 2); tr.w.Add(16); tr.flag.Add(0); }
            TrackLevel.Frames(tr);
            var F = new List<Frame>(); for (int i = 0; i < tr.Count; i++) { var r = Vector3.Cross(Vector3.up, tr.t[i]).normalized; F.Add(new Frame(tr.p[i] + Vector3.up * .15f, r, Vector3.up, tr.s[i])); }   // 15 cm up: the floor never z-fights the plaza
            List<Vector2> Ring(float rad) { var o = new List<Vector2>(); for (int k = 0; k <= NP; k++) { float a = -Mathf.PI + k / (float)NP * Mathf.PI * 2; o.Add(new Vector2(Mathf.Sin(a) * rad, R - Mathf.Cos(a) * rad)); } return o; }
            var inner = Ring(R); var outer = Ring(R + .7f);
            var floorSlice = inner.GetRange(13, 11); var wallA = inner.GetRange(0, 14); var wallB = inner.GetRange(23, NP + 1 - 23);
            K.Sweep(F, _ => floorSlice, Lib.Asphalt, collide: false);
            K.Sweep(F, _ => wallA, Lib.Pink, collide: false, uvU: .5f); K.Sweep(F, _ => wallB, Lib.Pink, collide: false, uvU: .5f);
            K.Sweep(F, _ => inner, Lib.Concrete, tag: "barrel", safe: true, grip: true, render: false);
            K.Sweep(F, _ => outer.GetRange(0, NP / 2 + 1 - 4), Lib.Concrete, flip: true, collide: false, uvU: .5f);
            K.Sweep(F, _ => outer.GetRange(NP / 2 + 4, NP / 2 + 1 - 4), Lib.Concrete, flip: true, collide: false, uvU: .5f);
            // rim rings at the mouths, light hoops inside, ribs and vines over the top
            foreach (var (f, o) in new[] { (F[0], -tr.t[0]), (F[^1], tr.t[^1]) })
                for (int k = 0; k < NP; k++)
                {
                    if (k >= 15 && k < 21) continue;  // leave the floor mouth flush
                    Vector3 P(List<Vector2> pr, int i) => f.p + f.r * pr[i].x + f.u * pr[i].y;
                    K.Quad(Lib.ConcreteWarm, P(inner, k), P(inner, k + 1), P(outer, k + 1), P(outer, k), o, 1);
                }
            for (int i = 6; i < F.Count - 6; i += 9)
            {
                var f = F[i]; var hoop = new List<Vector3>();
                for (int k = 22; k <= NP; k++) hoop.Add(f.p + f.r * inner[k].x * .985f + f.u * (R + (inner[k].y - R) * .985f));
                for (int k = 1; k <= 14; k++) hoop.Add(f.p + f.r * inner[k].x * .985f + f.u * (R + (inner[k].y - R) * .985f));
                K.Tube(hoop, .07f, 4, Lib.LedWarm);
                if (i % 18 == 6) C.Drape(f.p + f.r * -6 + f.u * (R * 2 + .5f), f.p + f.r * 6 + f.u * (R * 2 + .5f), f.r, .7f, R, .7f);
            }
            C.AddPad(F[0].p - tr.t[0] * 30, tr.t[0], 38);
            float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; foreach (var f in F) { x0 = Mathf.Min(x0, f.p.x); x1 = Mathf.Max(x1, f.p.x); z0 = Mathf.Min(z0, f.p.z); z1 = Mathf.Max(z1, f.p.z); }
            Use(x0 - R - 2, z0 - 40, x1 + R + 2, z1 + 4);
        }

        // ================================================================ HALO LOOP
        void Loop(Vector3 o)
        {
            const float R = 12, L = 14, HWD = 4f; var pts = new List<Vector3>(); var A = new Vector3(0, 0, 1);
            for (float x = -70; x < 0; x += 2) { float y = Mathf.Lerp(.06f, 1.2f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-70, -54, x))) - 1.2f; pts.Add(o + new Vector3(x, y, 0)); }
            for (int k = 0; k <= 96; k++) { float th = k / 96f * Mathf.PI * 2; pts.Add(o + new Vector3(R * Mathf.Sin(th), R * (1 - Mathf.Cos(th)), L * th / (Mathf.PI * 2))); }
            for (float x = 2; x <= 60; x += 2) { float y = Mathf.Lerp(1.2f, .06f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(44, 60, x))) - 1.2f; pts.Add(o + new Vector3(x, y, L)); }
            var F = new List<Frame>(); float s = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                var t = (pts[Mathf.Min(pts.Count - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]).normalized;
                var r = (-A - t * Vector3.Dot(-A, t)).normalized; var u = Vector3.Cross(t, r).normalized;
                if (i > 0) s += Vector3.Distance(pts[i], pts[i - 1]); F.Add(new Frame(pts[i], r, u, s));
            }
            var road = new List<Vector2> { new(-HWD - .6f, .45f), new(-HWD, 0), new(HWD, 0), new(HWD + .6f, .45f) };
            var under = new List<Vector2> { new(-HWD - .6f, .45f), new(-HWD - .6f, -.45f), new(HWD + .6f, -.45f), new(HWD + .6f, .45f) };
            K.Sweep(F, _ => road, Lib.Asphalt, tag: "loop", safe: true, grip: true);
            K.Sweep(F, _ => under, Lib.Pink, flip: true, collide: false);
            var e1 = new List<Vector3>(); var e2 = new List<Vector3>();
            for (int i = 0; i < F.Count; i += 2) { e1.Add(F[i].p + F[i].r * (HWD + .62f) + F[i].u * .5f); e2.Add(F[i].p - F[i].r * (HWD + .62f) + F[i].u * .5f); }
            K.Tube(e1, .06f, 4, Lib.LedVolt); K.Tube(e2, .06f, 4, Lib.LedVolt);
            // the gantry the loop hangs from, and the stage legs
            float top = o.y + 2 * R + 3;
            foreach (var z in new[] { -7f, L + 7 })
            {
                K.ChamferBox(new Vector3(o.x, top / 2, o.z + z), new Vector3(.8f, top / 2, .8f), Quaternion.identity, .2f, Lib.Dark, null, "pole", false);
                C.Drape(new Vector3(o.x - 1, top, o.z + z), new Vector3(o.x + 1, top, o.z + z), Vector3.left, 1, top - 3, .6f);
            }
            K.ChamferBox(new Vector3(o.x, top + .6f, o.z + L / 2), new Vector3(.9f, .6f, L / 2 + 8), Quaternion.identity, .2f, Lib.Dark, Lib.LedVolt);
            K.Box(new Vector3(o.x, (top + o.y + 2 * R + .5f) / 2, o.z + L * .5f), new Vector3(.12f, (top - o.y - 2 * R - .5f) / 2, .12f), Quaternion.identity, Lib.Steel);
            for (int i = 0; i < F.Count; i += 6) if (F[i].u.y > .9f && F[i].p.y > .7f) K.Box(new Vector3(F[i].p.x, (F[i].p.y - .45f) / 2, F[i].p.z), new Vector3(HWD, (F[i].p.y - .45f) / 2, .4f), Quaternion.LookRotation(Vector3.Cross(F[i].r, Vector3.up)), Lib.Dark);
            C.AddPad(o + new Vector3(-94, -1.2f, 0), Vector3.right, 42);
            C.Sign(o + new Vector3(-80, -1.2f, -HWD - 2), Vector3.back, 3, "LOOP", 0, true);
            Use(o.x - 100, o.z - 10, o.x + 64, o.z + L + 10);
        }

        // ================================================================ THE DROP: tower, climb, mega ramp, vine run
        void DropTower(Vector3 b)
        {
            const float H = 44, HS = 24;
            K.ChamferBox(b + Vector3.up * (H / 2), new Vector3(HS, H / 2, HS), Quaternion.identity, .12f, Lib.Facade, Lib.Concrete, "deck", true, new FacadeParams(3.6f, 3.4f, 7, 1));
            C.Drape(b + new Vector3(-HS, H, -HS - .6f), b + new Vector3(HS, H, -HS - .6f), Vector3.back, .5f, H - 14);
            C.Billboard(b + new Vector3(HS + 1.2f, 30, 0), Vector3.right, 28, 1, true);
            // the climb: a long ramp straight up the south face
            K.Prism(CityLevel.Straight(240, H, 12), 12, b + new Vector3(0, .05f, -HS - 240), 0, Lib.Asphalt, Lib.ConcreteWarm, "ramp", false, true);
            for (float z = -HS - 220; z < -HS; z += 40) C.Drape(b + new Vector3(6.1f, H * (z + HS + 240) / 240 - .5f, z), b + new Vector3(6.1f, H * (z + HS + 240) / 240 - .5f, z + 30), Vector3.right, .6f, H * (z + HS + 240) / 240 - 2, .7f);
            Use(b.x - 7, b.z - HS - 242, b.x + 7, b.z - HS);
            // MEGA: off the west face — roll-in, kicker, a 60 m gap, landing, quarter-pipe
            var roll = new List<Vector2>();
            for (int k = 0; k <= 16; k++) { float t = k / 16f; roll.Add(new Vector2(t * 52, H - 30 * (t * t * (3 - 2 * t)))); }
            for (int k = 1; k <= 8; k++) { float th = k * 3.2f * Mathf.Deg2Rad; roll.Add(new Vector2(52 + 26 * Mathf.Sin(th), 14 + 26 * (1 - Mathf.Cos(th)))); }
            var w0 = b + new Vector3(-HS, 0, 0);
            K.Prism(roll, 12, w0, -90, Lib.Asphalt, Lib.ConcreteWarm, "mega", false, false);
            var lipEnd = roll[^1]; megaLip = w0 + new Vector3(-lipEnd.x, lipEnd.y, 0);
            float gap = 50; var land = new List<Vector2>();
            for (int k = 0; k <= 14; k++) { float t = k / 14f; land.Add(new Vector2(t * 74, 14 * (1 - t * t * (3 - 2 * t)) + .02f)); }
            for (int k = 1; k <= 10; k++) { float th = k * 7f * Mathf.Deg2Rad; land.Add(new Vector2(74 + 12 + 12 * Mathf.Sin(th), 12 * (1 - Mathf.Cos(th)))); }
            land.Insert(15, new Vector2(86, 0));
            var l0 = megaLip + new Vector3(-gap, -megaLip.y + .05f, 0);
            K.Prism(land, 14, l0, -90, Lib.Asphalt, Lib.ConcreteWarm, "landing", false, true);
            megaLand0 = l0.x; megaLand1 = l0.x - 80;
            C.AddRing(megaLip + new Vector3(-gap * .45f, 9, 0), Vector3.left, 7);
            C.Sign(b + new Vector3(-HS - 3, H, 8), Vector3.left, 3, "MEGA", 0, true);
            C.AddPad(b + new Vector3(-6, H + .02f, 0), Vector3.left, 30);
            // the pit under the gap: planters, blossom, a fountain of vines from the lip
            for (int k = 0; k < 6; k++) C.veg.Add(Vegetation.Kind.Blossom, megaLip + new Vector3(-8 - k * 9, -megaLip.y + .4f, (k % 2 == 0 ? -6 : 6)), C.R(.8f, 1.1f));
            C.Drape(megaLip + new Vector3(0, -.3f, -6), megaLip + new Vector3(0, -.3f, 6), Vector3.left, 1, megaLip.y - 2, .8f);
            Use(l0.x - 100, b.z - 9, w0.x, b.z + 9);
            // VINE RUN: a snake channel off the east face, winding all the way down to the plaza
            var cp = new List<Vector3> { b + new Vector3(HS - 2, H, -10), b + new Vector3(HS + 4, H, -10), new(290, 40, 240), new(304, 34, 205), new(276, 28, 172), new(292, 22, 136), new(308, 16, 100), new(282, 10, 62), new(292, 4.5f, 26), new(292, .35f, -12) };
            var tr = new Track { closed = false }; var (pts, _) = TrackLevel.Resample(cp, false);
            for (int i = 0; i < pts.Count; i++) { tr.p.Add(pts[i]); tr.s.Add(i * 2); tr.w.Add(10); tr.flag.Add(0); }
            TrackLevel.Frames(tr);
            var F = new List<Frame>(); for (int i = 1; i < tr.Count; i++) F.Add(new Frame(tr.p[i], tr.r[i], tr.u[i], tr.s[i]));
            var ch = new List<Vector2> { new(-9.6f, 5.4f), new(-9f, 5.4f) };
            for (int k = 0; k <= 8; k++) { float th = (90 - k * 11.25f) * Mathf.Deg2Rad; ch.Add(new Vector2(-4 - Mathf.Sin(th) * 5, 5 - Mathf.Cos(th) * 5)); }
            for (int k = 1; k <= 8; k++) { float th = k * 11.25f * Mathf.Deg2Rad; ch.Add(new Vector2(4 + Mathf.Sin(th) * 5, 5 - Mathf.Cos(th) * 5)); }
            ch.AddRange(new[] { new Vector2(9f, 5.4f), new Vector2(9.6f, 5.4f), new Vector2(9.6f, -1.2f), new Vector2(-9.6f, -1.2f), new Vector2(-9.6f, 5.4f) });
            ch.Insert(2, new Vector2(-9, 5));
            K.Sweep(F, _ => ch, Lib.ConcreteWarm, tag: "snake", safe: true, grip: true, uvU: .4f);
            for (int i = 0; i < F.Count; i += 2) if (i % 6 == 0) K.Strip(F[i].p + F[i].r * -9.3f + F[i].u * 5.45f, F[Mathf.Min(F.Count - 1, i + 2)].p + F[Mathf.Min(F.Count - 1, i + 2)].r * -9.3f + F[Mathf.Min(F.Count - 1, i + 2)].u * 5.45f, F[i].u, .25f, .03f, Lib.LedWarm);
            for (int i = 8; i < F.Count; i += 14)
            {
                var f = F[i]; if (f.p.y > 6) K.ChamferBox(new Vector3(f.p.x, (f.p.y - 1.2f) / 2, f.p.z), new Vector3(2, (f.p.y - 1.2f) / 2, 2), Quaternion.LookRotation(Vector3.Cross(f.r, Vector3.up)), .3f, Lib.Concrete, null, "pillar", false);
                foreach (var sd in new[] { -1f, 1f }) C.Drape(f.p + f.r * sd * 9.7f + f.u * 5.3f - Vector3.Cross(f.r, Vector3.up) * 5, f.p + f.r * sd * 9.7f + f.u * 5.3f + Vector3.Cross(f.r, Vector3.up) * 5, f.r * sd, .7f, Mathf.Max(3, f.p.y + 3), .8f);
            }
            float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; foreach (var f in F) { x0 = Mathf.Min(x0, f.p.x); x1 = Mathf.Max(x1, f.p.x); z0 = Mathf.Min(z0, f.p.z); z1 = Mathf.Max(z1, f.p.z); }
            Use(x0 - 12, z0 - 4, x1 + 12, z1 + 4); Use(b.x - HS - 2, b.z - HS - 2, b.x + HS + 2, b.z + HS + 2);
        }

        // ================================================================ SPINE, WALL ARCS, KICKERS, FUNBOX
        void Spine(Vector3 c, float len)
        {
            var prof = new List<Vector2>();
            for (int k = 0; k <= 8; k++) { float th = k * 10 * Mathf.Deg2Rad; prof.Add(new Vector2(-12 + 9 * Mathf.Sin(th), 9 - 9 * Mathf.Cos(th))); }
            prof.Add(new Vector2(-.35f, 9.2f)); prof.Add(new Vector2(0, 9.45f)); prof.Add(new Vector2(.35f, 9.2f));
            for (int k = 8; k >= 0; k--) { float th = k * 10 * Mathf.Deg2Rad; prof.Add(new Vector2(12 - 9 * Mathf.Sin(th), 9 - 9 * Mathf.Cos(th))); }
            var F = Line(c + Vector3.left * len / 2, c + Vector3.right * len / 2);
            // frames run along +x: right is −z, so the profile is mirrored — normals still face up
            K.Sweep(F, _ => prof, Lib.Pink, tag: "spine", safe: true, grip: true, uvU: .5f);
            var poly = new List<Vector2>(prof);   // runs (−12,0) … (12,0); the floor edge closes it
            Cap(F[0], poly, Lib.Concrete, Vector3.left); Cap(F[^1], poly, Lib.Concrete, Vector3.right);
            K.Tube(new List<Vector3> { c + new Vector3(-len / 2, 9.45f, 0), c + new Vector3(len / 2, 9.45f, 0) }, .18f, 8, Lib.Alu);
            C.AddRing(c + Vector3.up * 17, Vector3.forward, 6);
            Use(c.x - len / 2 - 2, c.z - 13, c.x + len / 2 + 2, c.z + 13);
        }
        void WallArc(Vector3 c, float rad, float a0, float a1)
        {
            const float QR = 7, TOP = 14; var F = new List<Frame>(); var grow = new List<float>(); int n = Mathf.CeilToInt(Mathf.Abs(a1 - a0) * Mathf.Deg2Rad * rad / 2);
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                F.Add(new Frame(c + d * rad, d, Vector3.up, i * 2)); float e = Mathf.Min(i, n - i) * 2; grow.Add(Mathf.SmoothStep(.05f, 1, Mathf.Clamp01(e / 24)));
            }
            IList<Vector2> Prof(int i)
            {
                float g = grow[i]; var o = new List<Vector2> { new(-.01f, 0) };
                for (int k = 1; k <= 9; k++) { float th = k / 9f * Mathf.PI / 2; o.Add(new Vector2(QR * g * Mathf.Sin(th), QR * g * (1 - Mathf.Cos(th)))); }
                o.Add(new Vector2(QR * g, TOP * g)); o.Add(new Vector2(QR * g + 1.2f, TOP * g + .01f)); o.Add(new Vector2(QR * g + 1.2f, 0));
                return o;
            }
            // frame 'right' is the radial direction, so the wall always rises on the outside of the arc
            K.Sweep(F, Prof, Lib.ConcreteWarm, tag: "wall", safe: true, grip: true, uvU: .5f);
            for (int i = 0; i < F.Count - 1; i += 2) if (grow[i] > .95f) K.Strip(F[i].p + F[i].r * (QR - .05f) + Vector3.up * 8, F[i + 1].p + F[i + 1].r * (QR - .05f) + Vector3.up * 8, -F[i].r, .3f, .03f, Lib.LedPink);
            var mid = F[F.Count / 2]; C.Billboard(mid.p + mid.r * (QR + 1.4f) + Vector3.up * 24, -mid.r, 22, 7, true);
            C.Drape(F[n / 4].p + F[n / 4].r * (QR + 1.3f) + Vector3.up * TOP, F[3 * n / 4].p + F[3 * n / 4].r * (QR + 1.3f) + Vector3.up * TOP, mid.r, .6f, TOP - 4, .8f);
            C.AddRing(mid.p + mid.r * (QR - 2.5f) + Vector3.up * 7.5f, Vector3.Cross(Vector3.up, mid.r), 4.2f);
            Use(c.x - rad - 10, c.z - rad - 10, c.x + rad + 10, c.z + rad + 10);
        }
        void KickerLine()
        {
            var sizes = new[] { (14f, 18f), (20f, 22f), (26f, 28f), (32f, 32f) }; float x = -120;
            foreach (var (r, deg) in sizes)
            {
                var top = CityLevel.Curve(r, deg, 8); var end = top[^1];
                K.Prism(top, 9, new Vector3(x, .05f, -200), 90, Lib.Volt, Lib.ConcreteWarm, "kicker");
                C.AddRing(new Vector3(x + end.x + 24, end.y + 6 + deg * .2f, -200), Vector3.right, 5.5f);
                x += 62;
            }
            C.AddPad(new Vector3(-150, 0, -200), Vector3.right, 34);
            Use(-170, -212, 140, -188);
        }
        void Funbox(Vector3 c)
        {
            K.ChamferBox(c + Vector3.up * 1.5f, new Vector3(10, 1.5f, 10), Quaternion.identity, .3f, Lib.ConcreteWarm, Lib.Pink, "ramp", true);
            for (int k = 0; k < 4; k++) { float yaw = k * 90; var d = Quaternion.Euler(0, yaw, 0) * Vector3.forward; K.Prism(CityLevel.Straight(12, 3, 2), 20, c - d * 22 + Vector3.up * .05f, yaw, Lib.Asphalt, Lib.ConcreteWarm, "ramp", false, true); }
            C.AddRing(c + Vector3.up * 12, Vector3.forward, 6);
            Use(c.x - 23, c.z - 23, c.x + 23, c.z + 23);
        }

        // ================================================================ plaza, perimeter, planting, life
        void Plaza()
        {
            const float TS = 30;
            for (float x = -PLAZA; x < PLAZA - .1f; x += TS) for (float z = -PLAZA; z < PLAZA - .1f; z += TS)
            {
                float cx = x + TS / 2, cz = z + TS / 2;
                if (Mathf.Abs(cx) < HOLE && Mathf.Abs(cz) < HOLE) continue;
                var mat = ((int)((x + 1000) / TS) + (int)((z + 1000) / TS)) % 2 == 0 ? Lib.Concrete : Lib.ConcreteWarm;
                K.Region(new Vector3(cx, 0, cz));
                K.Quad(mat, new Vector3(x, 0, z), new Vector3(x + TS, 0, z), new Vector3(x + TS, 0, z + TS), new Vector3(x, 0, z + TS), Vector3.up, 1);
                K.Box(new Vector3(cx, -.5f, cz), new Vector3(TS / 2, .5f, TS / 2), Quaternion.identity, mat, tag: "plaza", safe: true, render: false);
            }
            // glowing joints every 60 m, skipping structures
            for (float x = -PLAZA + 60; x < PLAZA; x += 60) for (float z = -PLAZA; z < PLAZA; z += 10)
            {
                if (Mathf.Abs(x) < HOLE && Mathf.Abs(z + 5) < HOLE) continue; if (!Free(x, z + 5, 1)) continue;
                K.Strip(new Vector3(x, 0, z + .5f), new Vector3(x, 0, z + 9.5f), Vector3.up, .18f, .04f, Lib.LedWarm);
                if (Free(z + 5, x, 1) && !(Mathf.Abs(z + 5) < HOLE && Mathf.Abs(x) < HOLE)) K.Strip(new Vector3(z + .5f, 0, x), new Vector3(z + 9.5f, 0, x), Vector3.up, .18f, .04f, Lib.LedWarm);
            }
        }
        /// <summary>A mag-grip quarter-pipe running all the way round the inside of the park wall: carve the whole edge.</summary>
        void EdgePipe()
        {
            const float QR = 6, TOP = 9, RC = 34, IN = PLAZA - QR - 1.2f; var F = new List<Frame>(); float s = 0; Vector3 prev = default;
            for (int side = 0; side < 4; side++)
            {
                // a rounded square traced clockwise seen from above; frame 'right' points outward to the wall
                float a0 = side * 90; var d0 = Quaternion.Euler(0, a0, 0) * Vector3.forward; var along = Quaternion.Euler(0, a0, 0) * Vector3.right;
                for (float t = -(IN - RC); t < IN - RC; t += 3) { var p = d0 * IN + along * t; if (F.Count > 0) s += Vector3.Distance(p, prev); F.Add(new Frame(p + Vector3.up * .04f, d0, Vector3.up, s)); prev = p; }
                var cc = d0 * (IN - RC) + along * (IN - RC);
                for (int k = 0; k < 12; k++) { float a = (a0 + k * 7.5f) * Mathf.Deg2Rad; var dn = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); var p = cc + dn * RC; s += Vector3.Distance(p, prev); F.Add(new Frame(p + Vector3.up * .04f, dn, Vector3.up, s)); prev = p; }
            }
            var prof = new List<Vector2> { new(-.01f, 0) };
            for (int k = 1; k <= 9; k++) { float th = k / 9f * Mathf.PI / 2; prof.Add(new Vector2(QR * Mathf.Sin(th), QR * (1 - Mathf.Cos(th)))); }
            prof.Add(new Vector2(QR, TOP)); prof.Add(new Vector2(QR + 1.2f, TOP + .01f));
            K.Sweep(F, _ => prof, Lib.ConcreteWarm, true, "edge", true, true, uvU: .5f);
            for (int i = 0; i < F.Count; i += 2) { var f = F[i]; var g = F[(i + 1) % F.Count]; K.Strip(f.p + f.r * (QR - .05f) + Vector3.up * 6.5f, g.p + g.r * (QR - .05f) + Vector3.up * 6.5f, -f.r, .25f, .03f, i % 4 == 0 ? Lib.LedPink : Lib.LedWarm); }
            K.Tube(F.ConvertAll(f => f.p + f.r * (QR - .1f) + Vector3.up * (TOP - .12f)), .14f, 6, Lib.Alu);
        }
        void Perimeter()
        {
            // a low parapet wall, then a ring of overgrown towers leaning over the park, loud with ads
            for (int sd = 0; sd < 4; sd++)
            {
                var n = sd == 0 ? Vector3.forward : sd == 1 ? Vector3.back : sd == 2 ? Vector3.right : Vector3.left; var along = Vector3.Cross(Vector3.up, n);
                K.ChamferBox(-n * (PLAZA + 1.2f) + Vector3.up * 1.5f, new Vector3(PLAZA + 2.4f, 1.5f, 1.2f), Quaternion.LookRotation(n), .3f, Lib.ConcreteWarm, Lib.Moss, "wall", false);
                for (float a = -PLAZA + 20; a < PLAZA; a += C.R(36, 52))
                {
                    float w = C.R(22, 34), d = C.R(18, 26), h = C.R(70, 190), back = PLAZA + 6 + d / 2 + C.R(0, 30);
                    if (n.z < -.5f) h = C.R(24, 48);   // the north edge faces the low sun: keep it low so evening light floods the park
                    var bpos = -n * back + along * a; var q = Quaternion.LookRotation(n);
                    Tower(bpos, w, d, h, q, n);
                }
            }
        }
        void Tower(Vector3 b, float w, float d, float h, Quaternion q, Vector3 inward)
        {
            var mat = C.R() < .35f ? Lib.FacadeDark : Lib.Facade;
            K.ChamferBox(b + Vector3.up * (h / 2 - 2), new Vector3(w / 2, h / 2 + 2, d / 2), q, .9f, mat, Lib.Moss, "wall", false, new FacadeParams(3.6f, 3.4f, C.R(0, 99), C.rng.Next(3)));
            var face = b + inward * (d / 2); var along = Vector3.Cross(Vector3.up, inward);
            for (float y = 3.4f * 6; y < h - 3; y += 3.4f * 6)
            {
                K.Box(face + Vector3.up * (y - .55f) + inward * .5f, new Vector3(w / 2 + .6f, .6f, .6f), q, Lib.ConcreteWarm, Lib.Moss);
                C.Drape(face + Vector3.up * (y - .2f) + inward * 1.1f - along * (w / 2), face + Vector3.up * (y - .2f) + inward * 1.1f + along * (w / 2), inward, .65f, y - 2, C.R(.8f, 1.2f));
            }
            if (C.R() < .45f) C.Billboard(face + inward * 1.6f + Vector3.up * C.R(28, Mathf.Max(30, h * .6f)), inward, Mathf.Min(w * .85f, 30), C.rng.Next(8), true);
            for (int k = 0; k < C.rng.Next(1, 4); k++) { var pc = b + q * new Vector3(C.R(-w / 3, w / 3), h, C.R(-d / 3, d / 3)); float hh = C.R(8, 22); K.Cylinder(pc, .14f, pc.y + hh, pc.y, 6, Lib.Steel, null); K.Box(pc + Vector3.up * (hh + .2f), new Vector3(.35f, .35f, .35f), Quaternion.identity, C.R() < .5f ? Lib.Beacon : Lib.Beacon2); }
            if (C.R() < .4f) C.veg.Add(Vegetation.Kind.Blossom, b + Vector3.up * h, C.R(.8f, 1.1f));
        }
        void Planting()
        {
            for (int k = 0; k < 600 && k >= 0; k++)
            {
                float x = C.R(-PLAZA + 8, PLAZA - 8), z = C.R(-PLAZA + 8, PLAZA - 8);
                if (!Free(x, z, 9) || (Mathf.Abs(x) < HOLE + 6 && Mathf.Abs(z) < HOLE + 6)) continue;
                var q = Quaternion.Euler(0, C.R(0, 90), 0); K.ChamferBox(new Vector3(x, .45f, z), new Vector3(3.6f, .45f, 3.6f), q, .25f, Lib.ConcreteWarm, Lib.Moss, "planter", true);
                C.veg.Add(C.R() < .7f ? Vegetation.Kind.Blossom : Vegetation.Kind.Broadleaf, new Vector3(x, .9f, z), C.R(.75f, 1.1f));
                for (int s = 0; s < 3; s++) C.veg.Add(Vegetation.Kind.Shrub, new Vector3(x + C.R(-2.5f, 2.5f), .9f, z + C.R(-2.5f, 2.5f)), C.R(.6f, 1));
                Use(x - 4, z - 4, x + 4, z + 4);
            }
            // lantern wires strung across the open lanes
            for (int k = 0; k < 14; k++)
            {
                var a = new Vector3(C.R(-300, 300), 0, C.R(-300, 300)); var b = a + Quaternion.Euler(0, C.R(0, 180), 0) * Vector3.forward * C.R(40, 70);
                bool clear = true; for (float t = 0; t <= 1.001f && clear; t += .1f) { var m = Vector3.Lerp(a, b, t); clear = Free(m.x, m.z, 3) && !(Mathf.Abs(m.x) < HOLE + 4 && Mathf.Abs(m.z) < HOLE + 4); }
                if (!clear) continue;
                foreach (var p in new[] { a, b }) K.ChamferBox(p + Vector3.up * 4.5f, new Vector3(.18f, 4.5f, .18f), Quaternion.identity, .05f, Lib.Dark, null, "pole", false);
                C.Wire(a + Vector3.up * 8.8f, b + Vector3.up * 8.8f, 1.8f, true);
            }
        }
        void Life()
        {
            if (C.amb == null) return;
            for (int k = 0; k < 4; k++)
            {
                var lane = new List<Vector3>(); float y = 70 + k * 22, rr = 220 + k * 40;
                for (int i = 0; i < 48; i++) { float a = i / 48f * Mathf.PI * 2; lane.Add(new Vector3(Mathf.Cos(a) * rr, y + Mathf.Sin(a * 2) * 6, Mathf.Sin(a) * rr)); }
                C.amb.AddLane(lane, 14, k % 2 == 0 ? 36 : -32, k * 2);
            }
            foreach (var c in new[] { new Vector3(-150, 70, -120), new Vector3(160, 90, 150), new Vector3(0, 110, 260), new Vector3(-240, 80, 200) }) C.amb.AddFlock(c, C.R(25, 45), C.rng.Next(10, 16));
            C.amb.petals = true;
        }
    }
}
