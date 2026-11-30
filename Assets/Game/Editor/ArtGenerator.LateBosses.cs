using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// The areas' second, harder bosses (fought when an area comes third or fourth in a run) and what they leave
    /// about: Mossfang (Mossroot), its venom glob and puddle, and its achievement. First versions only: every file
    /// is the user's from then on. All creatures face right in the art.
    /// </summary>
    public static partial class ArtGenerator
    {
        /// <summary>A body drawn along a path of points: a disc at every step (radius from r0 to r1), a paler belly on
        /// the side the path's right hand points to, and dark scales along its back.</summary>
        static void Tube(Px p, Vector2[] path, float r0, float r1, Color32 body, Color32 belly, Color32 scale, Color32 moss, int seed)
        {
            float len = 0f;
            for (int i = 1; i < path.Length; i++) len += Vector2.Distance(path[i - 1], path[i]);
            int steps = Mathf.Max(2, Mathf.CeilToInt(len * 2f));
            Vector2 At(float t, out Vector2 dir)
            {
                float f = t * (path.Length - 1);
                int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, path.Length - 2);
                dir = (path[i + 1] - path[i]).normalized;
                return Vector2.Lerp(path[i], path[i + 1], f - i);
            }
            for (int s = 0; s <= steps; s++) { float t = s / (float)steps; var c = At(t, out _); p.Disc(c.x, c.y, Mathf.Lerp(r0, r1, t), body); }
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps; var c = At(t, out var d); float r = Mathf.Lerp(r0, r1, t);
                var n = new Vector2(d.y, -d.x);                    // the belly side
                p.Disc(c.x + n.x * r * 0.5f, c.y + n.y * r * 0.5f, r * 0.45f, belly);
            }
            for (int s = 0; s <= steps; s += 5)
            {
                float t = s / (float)steps; var c = At(t, out var d); float r = Mathf.Lerp(r0, r1, t);
                var n = new Vector2(-d.y, d.x);                    // the back
                int x = Mathf.RoundToInt(c.x + n.x * r * 0.45f), y = Mathf.RoundToInt(c.y + n.y * r * 0.45f);
                p.Set(x, y, scale); p.Set(x + 1, y, scale); p.Set(x, y - 1, scale);
                if (N(s, seed, 7) < 0.4f) { p.Set(x + (int)n.x * 2, y + (int)n.y * 2 + 1, moss); p.Set(x + 1 + (int)n.x * 2, y + (int)n.y * 2 + 1, moss); }
            }
        }

        static Vector2[] Bez(Vector2 a, Vector2 b, Vector2 c, int n = 12)
        {
            var r = new Vector2[n + 1];
            for (int i = 0; i <= n; i++) { float t = i / (float)n; r[i] = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * b + t * t * c; }
            return r;
        }

        static void LateBossArt()
        {
            MossfangArt();
            CindermawArt();
            RimecallerArt();
            ThunderhornArt();
            MycelordArt();
            ForemanArt();
            TombKingArt();
            CantorArt();
            KrakenArt();
            ChallengeBannerArt();
        }

        /// <summary>
        /// The Kraken: a great coral-red octopus on the rock (64 x 52; its arms on the floor, facing right). A great
        /// rounded mantle rising at the back, mottled, two big golden eyes with bar pupils low at the front, a siphon
        /// at its side, and its arms curling out over the floor to both sides, pale suckers beneath. 0 / 1 crawling,
        /// 2 mantle swollen (a bubble coming), 3 one arm raised high over it, 4 that arm brought down in front,
        /// 5 squirting ink, 6 spitting a bubble, 7 an arm drawn back low behind it (a lash coming). Its arm lying along
        /// the floor (88 x 16, root at the left), the bubble and the ink cloud.
        /// </summary>
        static void KrakenArt()
        {
            Color32 ol = C(40, 12, 20);
            Color32 body = C(198, 72, 80), bodyL = C(238, 124, 118), bodyLL = C(252, 170, 156), bodyD = C(132, 42, 60), bodyDD = C(88, 26, 44),
                    sucker = C(250, 208, 184), suckerD = C(214, 160, 140), eyeC = C(255, 214, 90), eyeD = C(220, 160, 50), pupil = C(28, 16, 18), spot = C(156, 48, 66);
            void Arm(Px p, Vector2 a, Vector2 b, Vector2 c, float r0, float r1, bool suckers)
            {
                var path = Bez(a, b, c, 16);
                for (int i = 0; i < path.Length; i++) { float t = i / (float)(path.Length - 1); p.Disc(path[i].x, path[i].y, Mathf.Lerp(r0, r1, t) + 0.6f, bodyDD); }
                for (int i = 0; i < path.Length; i++) { float t = i / (float)(path.Length - 1); p.Disc(path[i].x, path[i].y, Mathf.Lerp(r0, r1, t), t > 0.85f ? bodyD : body); }
                for (int i = 1; i < path.Length; i++)
                {
                    float t = i / (float)(path.Length - 1);
                    var d = (path[i] - path[i - 1]).normalized; var n = new Vector2(-d.y, d.x); if (n.y < 0f) n = -n;
                    float r = Mathf.Lerp(r0, r1, t);
                    p.Disc(path[i].x + n.x * r * 0.45f, path[i].y + n.y * r * 0.45f, r * 0.35f, bodyL);     // lit from above
                    if (suckers && i % 2 == 0 && r > 1.2f) p.Set(Mathf.RoundToInt(path[i].x - n.x * r * 0.7f), Mathf.RoundToInt(path[i].y - n.y * r * 0.7f), sucker);
                }
            }
            for (int f = 0; f < 8; f++)
            {
                var p = new Px(64, 52);
                bool swell = f == 2, raise = f == 3, slam = f == 4, ink = f == 5, spit = f == 6, coil = f == 7;
                float sh = f == 1 ? 1.5f : 0f;
                // the arms at the back and under it (behind the mantle)
                Arm(p, new Vector2(20, 10), new Vector2(8, 4 + sh), new Vector2(2, 9), 4f, 1.2f, true);
                Arm(p, new Vector2(24, 9), new Vector2(15, 1), new Vector2(7, 2 - sh * 0.5f), 4f, 1.2f, true);
                Arm(p, new Vector2(16, 16), new Vector2(4, 18), new Vector2(3, 26 + sh), 3.2f, 1f, false);
                // the mantle: a great rounded bulb rising at the back, mottled, lit from above
                float mr = swell ? 1.12f : 1f;
                Vector2 m = new Vector2(24f, 31f + (swell ? 1f : 0f));
                p.Ellipse(m.x, m.y, 17f * mr, 15f * mr, bodyDD);
                p.Ellipse(m.x, m.y + 0.5f, 16f * mr, 14f * mr, bodyD);
                p.Ellipse(m.x + 1f, m.y + 1.5f, 14.5f * mr, 12.5f * mr, body);
                p.Ellipse(m.x - 3f, m.y + 7f, 8f * mr, 4.5f * mr, bodyL);
                p.Ellipse(m.x - 5f, m.y + 9.5f, 3.5f, 1.6f, bodyLL);
                foreach (var (sx, sy, sr2) in new[] { (12f, 30f, 1.6f), (18f, 22f, 1.3f), (30f, 38f, 1.2f), (33f, 27f, 1.5f), (21f, 40f, 1f), (14f, 37f, 1.1f) })
                    p.Disc(sx, sy + (swell ? 1f : 0f), sr2 * mr, spot);
                // the head under the mantle, where the arms meet
                p.Ellipse(38f, 17f, 11f, 8f, bodyDD);
                p.Ellipse(38f, 17.5f, 10f, 7f, body);
                p.Ellipse(36f, 21f, 7f, 2.5f, bodyL);
                // the siphon at its side
                Vector2 sp = new Vector2(30f, 15f);
                p.Ellipse(sp.x, sp.y, 3.5f, 2.5f, bodyD);
                p.Ellipse(sp.x - 2f, sp.y - 0.5f, 1.6f, 1.4f, bodyDD);
                // the arms at the front
                Arm(p, new Vector2(40, 10), new Vector2(50, 2 + sh), new Vector2(60, 6), 4f, 1.2f, true);
                Arm(p, new Vector2(34, 9), new Vector2(42, 0), new Vector2(53, 1 + sh * 0.5f), 3.6f, 1.1f, true);
                switch (f)
                {
                    case 3: Arm(p, new Vector2(44, 15), new Vector2(55, 38), new Vector2(45, 47), 4.2f, 1.4f, true); break;      // raised high over it
                    case 4: Arm(p, new Vector2(44, 13), new Vector2(54, 6), new Vector2(63, 3), 4.2f, 2.6f, true); break;        // brought down in front
                    case 7: Arm(p, new Vector2(42, 11), new Vector2(36, 1), new Vector2(26, 3), 4.2f, 1.6f, true); break;        // drawn back low under it, coiled to lash
                    default: Arm(p, new Vector2(44, 13), new Vector2(56, 14 + sh), new Vector2(61, 22), 3.8f, 1.1f, true); break;  // curled, at rest
                }
                p.Outline(ol);
                // after the outline: the eyes, low at the front of the head - golden, bar pupils
                foreach (var ex in new[] { 40.5f, 47.5f })
                {
                    float ey = 20f;
                    p.Ellipse(ex, ey, 3.4f, 3f, ol);
                    p.Ellipse(ex, ey, 2.7f, 2.3f, eyeC);
                    p.Ellipse(ex, ey - 1f, 2.2f, 1f, eyeD);
                    p.Rect(Mathf.RoundToInt(ex - 1.5f), Mathf.RoundToInt(ey - 0.5f), 3, 1, pupil);
                    p.Set(Mathf.RoundToInt(ex - 1f), Mathf.RoundToInt(ey + 1f), C(255, 246, 200));
                    p.Line(Mathf.RoundToInt(ex - 2.5f), Mathf.RoundToInt(ey + 3f), Mathf.RoundToInt(ex + 2f), Mathf.RoundToInt(ey + (raise || slam || coil ? 2f : 3.5f)), bodyDD);   // the brow (angry when it strikes)
                }
                if (ink) foreach (var (ix, iy, ir) in new[] { (25f, 14f, 2.6f), (21f, 12f, 2.2f), (18f, 15f, 1.8f) }) p.Disc(ix, iy, ir, C(24, 16, 32));
                if (spit || swell) foreach (var (bx, by) in new[] { (52, 26), (55, 30), (50, 31) }) { p.Set(bx, by, C(180, 230, 255)); p.Set(bx + 1, by + 1, C(230, 250, 255)); }
                Save(p, $"Sprites/Bosses/kraken_{f}", new Vector2(0.5f, 0f));
            }
            {
                // its arm lying along the floor: a long tapering arm, root at the left, suckers along its underside
                var t = new Px(88, 16);
                for (int x = 0; x < 88; x++)
                {
                    float k = x / 87f, r = Mathf.Lerp(6.5f, 1.4f, k);
                    float cy = 6.5f + Mathf.Sin(k * 9f) * 1.2f * k;
                    t.Disc(x, cy, r + 0.6f, bodyDD);
                }
                for (int x = 0; x < 88; x++)
                {
                    float k = x / 87f, r = Mathf.Lerp(6.5f, 1.4f, k);
                    float cy = 6.5f + Mathf.Sin(k * 9f) * 1.2f * k;
                    t.Disc(x, cy, r, body);
                    t.Disc(x, cy + r * 0.45f, r * 0.35f, bodyL);
                    if (x % 5 == 2 && r > 1.6f) { t.Disc(x, cy - r * 0.65f, Mathf.Max(0.6f, r * 0.28f), sucker); t.Set(x, Mathf.RoundToInt(cy - r * 0.65f), suckerD); }
                }
                t.Outline(ol);
                Save(t, "Sprites/Bosses/krakenarm", new Vector2(0.5f, 0.05f));
            }
            {
                // the bubble of seawater: a clear sphere, a rim of light, a bright glint
                var b = new Px(22, 22);
                b.Disc(11f, 11f, 10f, C(120, 200, 255, 110));
                b.Disc(11f, 11f, 8.6f, C(160, 220, 255, 60));
                for (int a = 0; a < 360; a += 4) { float r = 9.6f; b.Set(Mathf.RoundToInt(11 + Mathf.Cos(a * Mathf.Deg2Rad) * r), Mathf.RoundToInt(11 + Mathf.Sin(a * Mathf.Deg2Rad) * r), C(200, 240, 255, 220)); }
                b.Ellipse(7f, 15f, 2.6f, 1.6f, C(255, 255, 255, 230)); b.Set(14, 6, C(255, 255, 255, 200)); b.Set(15, 7, C(220, 245, 255, 160));
                Save(b, "Sprites/Bosses/krakenbubble", PCenter);
            }
            {
                // the ink: a billowing black cloud
                var c = new Px(52, 40);
                foreach (var (cx, cy, cr) in new[] { (26f, 18f, 14f), (14f, 16f, 10f), (38f, 15f, 11f), (20f, 27f, 10f), (33f, 27f, 9f), (9f, 22f, 6f), (44f, 23f, 6f) })
                    c.Disc(cx, cy, cr, C(255, 255, 255));
                foreach (var (cx, cy, cr) in new[] { (22f, 25f, 5f), (34f, 22f, 4f), (16f, 18f, 3.5f) })
                    c.Disc(cx, cy, cr, C(200, 190, 220));
                Save(c, "Sprites/Bosses/inkcloud", PCenter);
            }
        }

        /// <summary>
        /// The Cantor: a colossus of dark geode rock standing upright and square to the viewer, the way golems are
        /// drawn (64 x 60; feet at the bottom). Built evenly on both sides: a broad chest, a small head sunk between
        /// two great boulder shoulders, each crowned with a cluster of amethyst, two long arms hanging to fists studded
        /// with amethyst, two thick legs - and in the middle of its chest the geode heart, glowing, with cracks of the
        /// same light running out through the rock. Lit from above. 0 / 1 walking, 2 one arm raised (a chunk of
        /// amethyst in its fist), 3 both fists stamped, 4 singing (arms wide, head back, the heart blazing), 5 both
        /// fists raised overhead (about to fall forward), 6 spent (slumped, its light dimmed), 7 fallen on its face,
        /// 8 throwing (one arm flung out). The chunk of amethyst it throws.
        /// </summary>
        static void CantorArt()
        {
            Color32 ol = C(18, 12, 22);
            Color32 rock = C(84, 72, 94), rockL = C(124, 110, 136), rockLL = C(166, 152, 178), rockD = C(52, 44, 62), rockDD = C(36, 30, 46),
                    rim = C(206, 192, 214), rimD = C(150, 136, 160),
                    ame = C(176, 96, 236), ameL = C(236, 196, 255), ameD = C(104, 46, 160), ameDD = C(70, 30, 110),
                    core = C(255, 120, 236), coreL = C(255, 226, 252), vein = C(214, 90, 220), veinD = C(120, 56, 140), eye = C(255, 190, 255), dark = C(26, 14, 30);
            const float W = 63f;          // mirror: a point at x on the left half is at W - x on the right
            void Spike(Px p, float x, float y, float len, float ang, float w = 1f)
            {
                var d = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
                var n = new Vector2(-d.y, d.x);
                if (n.y < 0f) n = -n;          // the pale face always on the upper side, lit from above
                for (int i = 0; i <= len; i++)
                {
                    float t = i / len, r = Mathf.Lerp(3f * w, 0.5f, t * t);
                    p.Disc(x + d.x * i, y + d.y * i, r, t < 0.2f ? ameDD : t < 0.45f ? ameD : ame);
                    if (t > 0.15f) p.Disc(x + d.x * i + n.x * r * 0.45f, y + d.y * i + n.y * r * 0.45f, r * 0.4f, t > 0.75f ? ameL : C(204, 150, 250));
                }
                p.Set(Mathf.RoundToInt(x + d.x * len), Mathf.RoundToInt(y + d.y * len), ameL);
            }
            void Limb(Px p, Vector2 a, Vector2 b, float r0, float r1, Color32 col)
            {
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * 1.5f);
                for (int i = 0; i <= steps; i++) { float t = i / (float)steps; var c = Vector2.Lerp(a, b, t); p.Disc(c.x, c.y, Mathf.Lerp(r0, r1, t), col); }
            }
            void Arm(Px p, Vector2 sh, Vector2 fist, bool chunk)
            {
                // shoulder to elbow to fist; the elbow bends outward, away from the body
                float side = sh.x < 32f ? -1f : 1f;
                Vector2 elbow = Vector2.Lerp(sh, fist, 0.5f) + new Vector2(side * 3.5f, 0f);
                Limb(p, sh, elbow, 5f, 4.2f, rockD);
                Limb(p, sh + new Vector2(0f, 1f), elbow + new Vector2(0f, 1f), 3.6f, 3f, rock);
                Limb(p, elbow, fist, 4.2f, 3.8f, rockD);
                Limb(p, elbow + new Vector2(0f, 0.8f), fist + new Vector2(0f, 0.8f), 3f, 2.6f, rock);
                p.Disc(elbow.x, elbow.y + 1f, 1.4f, rockL);
                // the fist, studded with amethyst on the knuckles
                p.Ellipse(fist.x, fist.y, 6f, 5f, rockDD);
                p.Ellipse(fist.x, fist.y + 0.5f, 5f, 4f, rock);
                p.Ellipse(fist.x, fist.y + 2.5f, 3.5f, 1.4f, rockL);
                Spike(p, fist.x + side * 2f, fist.y + 2.5f, 4f, 90f + side * -30f, 0.5f);
                Spike(p, fist.x - side * 1.5f, fist.y + 3f, 3.5f, 90f + side * 25f, 0.45f);
                if (chunk) Spike(p, fist.x, fist.y + 4f, 8f, 90f, 0.9f);
            }
            for (int f = 0; f < 9; f++)
            {
                if (f == 7) continue;
                var p = new Px(64, 60);
                bool spent = f == 6, sing = f == 4, stamp = f == 3, overhead = f == 5;
                int dy = spent ? -3 : stamp ? -2 : overhead ? 1 : 0;
                float headUp = sing ? 2f : spent ? -3f : 0f;
                // where the fists are (left, right)
                Vector2 fl, fr;
                switch (f)
                {
                    case 0: fl = new Vector2(8, 11); fr = new Vector2(W - 8, 13); break;
                    case 1: fl = new Vector2(8, 13); fr = new Vector2(W - 8, 11); break;
                    case 2: fl = new Vector2(8, 11); fr = new Vector2(W - 9, 48); break;
                    case 3: fl = new Vector2(10, 4); fr = new Vector2(W - 10, 4); break;
                    case 4: fl = new Vector2(3, 36); fr = new Vector2(W - 3, 36); break;
                    case 5: fl = new Vector2(26, 57); fr = new Vector2(W - 26, 57); break;
                    case 6: fl = new Vector2(10, 6); fr = new Vector2(W - 10, 6); break;
                    default: fl = new Vector2(8, 11); fr = new Vector2(W - 2, 40); break;    // 8: throwing
                }
                Vector2 sl = new Vector2(13, 41 + dy), sr = new Vector2(W - 13, 41 + dy);
                // the amethyst on its shoulders (behind the shoulders themselves)
                foreach (var (sx, sy, len, ang, w) in new[] { (14f, 47f, 13f, 104f, 1.15f), (8f, 45f, 10f, 138f, 0.95f), (19f, 48f, 8f, 84f, 0.75f), (4f, 41f, 6f, 160f, 0.6f) })
                {
                    Spike(p, sx, sy + dy, len, ang, w);
                    Spike(p, W - sx, sy + dy, len, 180f - ang, w);
                }
                // the legs: two thick columns, a plate on each knee, broad feet; walking, they take turns lifting
                int ll = f == 1 ? 3 : 0, lr = f == 0 ? 3 : 0;
                foreach (var (lx, lift) in new[] { (24f, ll), (W - 24f, lr) })
                {
                    int x0 = Mathf.RoundToInt(lx - 5f);
                    p.Rect(x0, lift + 3, 10, 15 + dy - lift, rockD);
                    p.Rect(x0 + 2, lift + 4, 6, 12 + dy - lift, rock);
                    p.Ellipse(lx, lift + 10f + dy * 0.5f, 5f, 2.5f, rockL);
                    p.Rect(x0 - 2, lift, 14, 4, rockDD); p.Rect(x0 - 1, lift + 3, 12, 1, rock);
                }
                // the hips and the body: a broad chest over a narrower waist
                p.Ellipse(32f, 19f + dy, 14f, 6f, rockDD);
                p.Ellipse(32f, 24f + dy, 13f, 8f, rockD);
                p.Ellipse(32f, 33f + dy, 19f, 12f, rockDD);
                p.Ellipse(32f, 33.5f + dy, 18f, 11f, rockD);
                p.Ellipse(32f, 35f + dy, 16f, 9f, rock);
                p.Ellipse(32f, 40f + dy, 14f, 3.5f, rockL);            // light across the top of the chest
                foreach (var (cx, cy) in new[] { (20, 30), (24, 38), (17, 35) }) { p.Set(cx, cy + dy, rockDD); p.Set(63 - cx, cy + dy, rockDD); }
                // the arms
                Arm(p, sl, fl, false);
                Arm(p, sr, fr, f == 2);
                // the shoulders: two great boulders over the arms
                foreach (var shx in new[] { sl.x, sr.x })
                {
                    p.Ellipse(shx, sl.y, 8.5f, 7f, rockDD);
                    p.Ellipse(shx, sl.y + 0.5f, 7.5f, 6f, rock);
                    p.Ellipse(shx, sl.y + 3f, 5f, 2.5f, rockL);
                    p.Ellipse(shx - 1f, sl.y + 4f, 2f, 1f, rockLL);
                }
                // the geode heart in the middle of its chest, and the cracks of its light
                Vector2 h = new Vector2(31.5f, 31f + dy);
                Color32 vc = spent ? veinD : vein;
                foreach (var (ex, ey) in new[] { (-13f, 7f), (-9f, -10f), (-15f, -1f), (-5f, -13f) })
                    foreach (int s in new[] { -1, 1 })
                    {
                        Vector2 b = new Vector2(h.x + s * ex, h.y + ey);
                        Vector2 m = Vector2.Lerp(h, b, 0.5f) + new Vector2(0f, ex * 0.12f * s);
                        p.Line((int)h.x, (int)h.y, (int)m.x, (int)m.y, vc); p.Line((int)m.x, (int)m.y, (int)b.x, (int)b.y, vc);
                    }
                p.Ellipse(h.x, h.y, 7f, 8f, rimD); p.Ellipse(h.x, h.y, 6f, 7f, rim);
                p.Ellipse(h.x, h.y, 4.5f, 5.5f, dark);
                foreach (var (cx, cy, cr) in new[] { (-2.5f, 2.5f, 1.7f), (2.5f, 2.5f, 1.7f), (-2.5f, -2.5f, 1.7f), (2.5f, -2.5f, 1.7f), (0f, 4.5f, 1.2f), (0f, -4.5f, 1.2f) })
                    p.Disc(h.x + cx, h.y + cy, cr, sing ? ame : spent ? ameDD : ameD);
                p.Disc(h.x, h.y, sing ? 2.8f : spent ? 1.2f : 2f, sing ? core : spent ? veinD : vein);
                if (!spent) p.Disc(h.x, h.y + 0.5f, sing ? 1.3f : 0.8f, sing ? coreL : core);
                // the head, sunk low between the shoulders, under a heavy brow
                float hy = 47f + dy + headUp;
                p.Ellipse(32f, hy, 7.5f, 6.5f, rockDD);
                p.Ellipse(32f, hy + 0.5f, 6.5f, 5.5f, rock);
                p.Ellipse(32f, hy + 3.5f, 6f, 2f, rockL);                   // the brow
                p.Ellipse(32f, hy - 3.5f, 5f, 2f, rockD);                   // the jaw
                p.Outline(ol);
                // after the outline: the eyes, the mouth, glints
                Color32 e2 = spent ? veinD : eye;
                int hyI = Mathf.RoundToInt(hy);
                p.Line(26, hyI + 2, 37, hyI + 2, rockDD);
                p.Rect(28, hyI, 3, 2, e2); p.Rect(33, hyI, 3, 2, e2);
                if (!spent) { p.Set(29, hyI + 1, coreL); p.Set(34, hyI + 1, coreL); }
                p.Rect(29, hyI - 3, 6, 1, spent ? veinD : sing ? core : vein);
                if (sing) { p.Rect(30, hyI - 5, 4, 2, core); foreach (var (rx, ry) in new[] { (6, 52), (57, 52), (2, 24), (61, 24), (14, 57), (49, 57) }) { p.Set(rx, ry, ameL); p.Set(rx + 1, ry, ame); p.Set(rx, ry + 1, ame); } }
                if (stamp) foreach (var (rx, ry) in new[] { (2, 2), (61, 2), (4, 6), (59, 6) }) p.Set(rx, ry, rimD);
                Save(p, $"Sprites/Bosses/cantor_{f}", new Vector2(0.5f, 0f));
            }
            {
                // 7: fallen flat on its face - a long hulk along the floor seen from the side, the amethyst of its
                // shoulders up, its fists out in front
                var p = new Px(64, 60);
                foreach (var (sx, sy, len, ang, w) in new[] { (22f, 14f, 13f, 100f, 1.1f), (30f, 15f, 10f, 78f, 0.95f), (15f, 13f, 9f, 125f, 0.8f), (37f, 14f, 6f, 64f, 0.65f) })
                    Spike(p, sx, sy, len, ang, w);
                p.Rect(2, 1, 12, 5, rockDD);                                                     // the legs, flat behind it
                p.Ellipse(30f, 8f, 21f, 8f, rockDD);
                p.Ellipse(30f, 8.5f, 20f, 7f, rockD);
                p.Ellipse(28f, 10f, 16f, 4.5f, rock);
                p.Ellipse(24f, 12f, 8f, 2f, rockL);
                p.Line(30, 6, 40, 9, veinD); p.Line(30, 6, 22, 3, veinD);
                p.Ellipse(52f, 6f, 6.5f, 5f, rockDD); p.Ellipse(52.5f, 6.5f, 5.5f, 4f, rock);   // the head, face down
                p.Ellipse(59f, 3.5f, 5f, 3.5f, rockDD); p.Ellipse(59f, 4f, 4f, 2.6f, rock);     // a fist flung out ahead
                p.Outline(ol);
                p.Set(56, 4, veinD);
                Save(p, "Sprites/Bosses/cantor_7", new Vector2(0.5f, 0f));
            }
            {
                // the chunk of amethyst it throws: a cluster of points round a dark root
                var m = new Px(14, 14);
                Spike(m, 7f, 4f, 8f, 90f, 0.8f); Spike(m, 6f, 5f, 6f, 140f, 0.6f); Spike(m, 8f, 5f, 6f, 40f, 0.6f);
                m.Ellipse(7f, 4f, 3.5f, 2.5f, rockD);
                m.Outline(ol);
                Save(m, "Sprites/Bosses/cantorgem", PCenter);
            }
        }

        /// <summary>
        /// The Tomb King: a mummified king (32 x 44; feet at the bottom, facing right) - wrappings, a broad gold
        /// collar, a striped headdress and a gilded mask with glowing eyes, a khopesh. 0 / 1 walking, 2 blade raised,
        /// 3 thrown (arm out, hand empty), 4 sweeping, 5 dazed (slumped), 6 arms raised. His sarcophagus (22 x 38:
        /// closed, eyes glowing, open) and the khopesh on its own (thrown, it spins).
        /// </summary>
        static void TombKingArt()
        {
            Color32 ol = C(30, 22, 16);
            Color32 wrap = C(214, 200, 166), wrapD = C(168, 150, 116), gap = C(70, 54, 40), gold = C(236, 190, 70), goldD = C(168, 122, 40),
                    blue = C(44, 72, 150), eye = C(130, 240, 255), bronze = C(214, 174, 96), bronzeD = C(150, 112, 56), grip = C(90, 60, 40);
            void Blade(Px p, Vector2 hand, float ang)
            {
                // a khopesh: a short grip, then the blade curving out like a sickle
                var d = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
                var n = new Vector2(-d.y, d.x);
                for (int i = 0; i <= 3; i++) p.Disc(hand.x + d.x * i, hand.y + d.y * i, 0.8f, grip);
                var path = Bez(hand + d * 3f, hand + d * 8f + n * 1f, hand + d * 10f - n * 3.5f, 10);
                for (int i = 0; i < path.Length; i++) p.Disc(path[i].x, path[i].y, Mathf.Lerp(1.6f, 0.8f, i / (float)path.Length), i < 3 ? bronzeD : bronze);
            }
            for (int f = 0; f < 7; f++)
            {
                var p = new Px(32, 44);
                bool dazed = f == 5;
                int dy = dazed ? -2 : 0;
                // legs, wrapped
                int l1 = f == 1 ? 2 : 0, l2 = f == 0 ? 2 : 0;
                p.Rect(11, l1, 4, 13 - l1, wrapD); p.Rect(18, l2, 4, 13 - l2, wrapD);
                p.Rect(11, l1 + 1, 4, 1, gap); p.Rect(18, l2 + 1, 4, 1, gap);
                // the body, wrapped round and round
                p.Rect(9, 12, 15, 18 + dy, wrap);
                for (int y = 13; y < 30 + dy; y += 3) p.Line(9, y, 23, y + 1, wrapD);
                p.Set(12, 17, gap); p.Set(19, 22, gap); p.Set(14, 25, gap);
                // a loose end of wrapping hanging behind
                p.Line(9, 26 + dy, 6, 16 + dy, wrapD); p.Line(8, 26 + dy, 5, 17 + dy, wrap);
                // the broad gold collar
                p.Ellipse(16f, 29f + dy, 9f, 3f, goldD); p.Ellipse(16f, 29.5f + dy, 8f, 2f, gold);
                p.Line(9, 29 + dy, 23, 29 + dy, blue);
                // the headdress: striped gold and blue, falling to the shoulders
                int hy = 31 + dy;
                for (int y = 0; y < 11; y++)
                {
                    int w = y < 7 ? 7 : 7 - (y - 7);
                    p.Rect(16 - w, hy + y, w * 2 + 1, 1, y % 2 == 0 ? gold : blue);
                }
                // the gilded mask, the eyes, the false beard
                p.Rect(16, hy + 1, 7, 8, gold); p.Rect(17, hy + 2, 5, 6, C(250, 214, 110));
                p.Rect(16, hy - 2, 3, 3, blue);
                p.Rect(19, hy - 2, 2, 3, gold);
                // arms and the blade
                Vector2 hand;
                switch (f)
                {
                    case 2: hand = new Vector2(22, 38); p.Line(21, 27, 22, 37, wrapD); p.Line(22, 27, 23, 37, wrap); Blade(p, hand, 100f); break;
                    case 3: hand = new Vector2(29, 24); p.Line(21, 26, 29, 24, wrapD); p.Line(21, 25, 29, 23, wrap); break;
                    case 4: hand = new Vector2(28, 20); p.Line(21, 25, 28, 20, wrapD); p.Line(21, 24, 28, 19, wrap); Blade(p, hand, -5f); break;
                    case 5: hand = new Vector2(24, 10); p.Line(21, 24, 24, 11, wrapD); Blade(p, hand, -80f); break;
                    case 6: hand = new Vector2(26, 40); p.Line(21, 27, 26, 40, wrapD); p.Line(22, 27, 27, 40, wrap); p.Line(10, 27, 5, 40, wrapD); p.Line(11, 27, 6, 40, wrap); Blade(p, hand, 80f); break;
                    default: hand = new Vector2(23, 14); p.Line(21, 26, 23, 15, wrapD); p.Line(22, 26, 24, 15, wrap); Blade(p, hand, -60f); break;
                }
                p.Outline(ol);
                // after the outline: the eyes glow (dimmed when dazed)
                Color32 e2 = dazed ? C(80, 120, 130) : eye;
                p.Rect(18, hy + 5, 2, 1, e2); p.Rect(21, hy + 5, 1, 1, e2);
                Save(p, $"Sprites/Bosses/tombking_{f}", new Vector2(0.5f, 0f));
            }
            // the sarcophagus: upright, a gilded mask over a painted body; closed, eyes glowing, open
            for (int f = 0; f < 3; f++)
            {
                var s = new Px(22, 38);
                s.Ellipse(11f, 19f, 10f, 18.5f, goldD);
                s.Ellipse(11f, 19f, 9f, 17.5f, f == 2 ? C(30, 22, 18) : C(196, 150, 70));
                if (f != 2)
                {
                    for (int y = 4; y < 24; y += 4) s.Rect(4, y, 14, 2, blue);
                    s.Rect(3, 22, 16, 2, gold);
                    s.Ellipse(11f, 30f, 6f, 6f, gold); s.Ellipse(11f, 29.5f, 4.5f, 4.8f, C(250, 214, 110));
                    for (int y = 0; y < 6; y++) { s.Set(4, 26 + y, blue); s.Set(17, 26 + y, blue); }
                    s.Rect(9, 22, 4, 3, goldD);
                }
                else { s.Line(4, 6, 18, 34, C(60, 44, 30)); }
                s.Outline(ol);
                if (f == 1) { s.Rect(8, 30, 2, 2, eye); s.Rect(12, 30, 2, 2, eye); s.Set(7, 31, C(200, 255, 255)); s.Set(14, 31, C(200, 255, 255)); }
                else if (f == 0) { s.Rect(8, 30, 2, 1, C(40, 40, 50)); s.Rect(12, 30, 2, 1, C(40, 40, 50)); }
                Save(s, $"Sprites/Props/sarcophagus_{f}", new Vector2(0.5f, 0f));
            }
            {
                var k = new Px(16, 16);
                Blade(k, new Vector2(3, 8), 0f);
                k.Outline(ol);
                Save(k, "Sprites/Bosses/khopesh", PCenter);
            }
        }

        /// <summary>
        /// The Foreman: an iron overseer (48 x 48; its feet on the bottom of the picture, facing right). A riveted
        /// barrel of a body with a furnace window in its chest, a horseshoe magnet on its front, a small head with a
        /// glowing visor, a smokestack and the hall's lever on its back, a hammer for a right arm. 0 / 1 walking,
        /// 2 pulling the lever, 3 magnet glowing, 4 hammer raised, 5 hammer down in the floor in front, 6 venting.
        /// </summary>
        static void ForemanArt()
        {
            Color32 ol = C(20, 18, 20);
            Color32 iron = C(96, 98, 106), ironL = C(136, 140, 150), ironD = C(62, 62, 70), rivet = C(176, 180, 188),
                    fire = C(255, 150, 60), fireL = C(255, 220, 130), grate = C(50, 30, 24), visor = C(255, 190, 80),
                    magR = C(196, 56, 48), magS = C(210, 214, 222), magGlow = C(130, 200, 255), wood = C(140, 98, 60),
                    knob = C(220, 60, 50), hamH = C(70, 70, 78), hamL = C(120, 122, 132), handle = C(110, 80, 52), steam = C(236, 236, 242, 200);
            for (int f = 0; f < 7; f++)
            {
                var p = new Px(48, 48);
                // the lever on its back (behind the body): upright, or pulled back
                if (f == 2) { p.Line(14, 34, 5, 44, wood); p.Line(15, 34, 6, 44, wood); p.Disc(5f, 44.5f, 2f, knob); }
                else { p.Line(14, 34, 12, 46, wood); p.Line(15, 34, 13, 46, wood); p.Disc(12.5f, 46f, 1.8f, knob); }
                // the smokestack
                p.Rect(8, 30, 5, 12, ironD); p.Rect(7, 41, 7, 2, iron);
                // legs: two thick iron legs; walking, they take turns
                int l1 = f == 1 ? 2 : 0, l2 = f == 0 ? 2 : 0;
                p.Rect(15, l1, 6, 13 - l1, ironD); p.Rect(14, l1, 8, 3, iron);
                p.Rect(27, l2, 6, 13 - l2, ironD); p.Rect(26, l2, 8, 3, iron);
                // the body: a riveted barrel
                p.Ellipse(24f, 25f, 15f, 13.5f, ironD);
                p.Ellipse(24f, 25.5f, 14f, 12.5f, iron);
                p.Ellipse(20f, 29f, 7f, 7f, ironL);
                p.Rect(10, 17, 28, 2, ironD);
                foreach (var (rx, ry) in new[] { (12, 18), (17, 18), (31, 18), (36, 18), (11, 30), (37, 30) }) p.Set(rx, ry, rivet);
                // the furnace window in its chest
                p.Rect(17, 21, 10, 8, grate);
                p.Rect(18, 22, 8, 6, fire); p.Rect(19, 23, 6, 3, fireL);
                for (int gx = 19; gx <= 25; gx += 2) p.Rect(gx, 21, 1, 8, grate);
                // the horseshoe magnet on its front
                Color32 mc = f == 3 ? magGlow : magR;
                p.Rect(33, 20, 3, 10, mc); p.Rect(33, 28, 7, 3, mc); p.Rect(33, 20, 7, 2, mc);
                p.Rect(38, 22, 2, 1, magS); p.Rect(38, 29, 2, 1, magS);
                // the head: a small dome, a visor slit
                p.Ellipse(25f, 40f, 6.5f, 4.5f, ironD); p.Ellipse(25f, 40.5f, 5.5f, 3.6f, iron);
                // the hammer arm
                switch (f)
                {
                    case 4:      // raised over its head
                        p.Line(33, 32, 37, 42, handle); p.Line(34, 32, 38, 42, handle);
                        p.Rect(32, 41, 12, 6, hamH); p.Rect(33, 44, 10, 2, hamL);
                        break;
                    case 5:      // down in the floor in front of it
                        p.Line(34, 20, 42, 6, handle); p.Line(35, 20, 43, 6, handle);
                        p.Rect(39, 0, 9, 8, hamH); p.Rect(40, 5, 7, 2, hamL);
                        break;
                    default:     // hanging at its side
                        p.Line(36, 24, 39, 12, handle); p.Line(37, 24, 40, 12, handle);
                        p.Rect(35, 6, 9, 7, hamH); p.Rect(36, 10, 7, 2, hamL);
                        break;
                }
                p.Rect(33, 22, 5, 5, ironD);      // the shoulder
                p.Outline(ol);
                // after the outline: the visor, the steam
                p.Rect(26, 40, 5, 1, f == 5 || f == 6 ? C(180, 110, 60) : visor);
                if (f == 3) foreach (var (sx, sy) in new[] { (42, 24), (44, 27), (42, 30), (45, 22) }) p.Set(sx, sy, magGlow);
                if (f == 6)
                    foreach (var (sx, sy, r) in new[] { (10f, 45f, 2.4f), (8f, 47f, 1.8f), (13f, 47f, 1.6f), (4f, 22f, 2f), (44f, 18f, 2f) })
                        p.Disc(sx, sy, r, steam);
                Save(p, $"Sprites/Bosses/foreman_{f}", new Vector2(0.5f, 0f));
            }
        }

        /// <summary>
        /// The Mycelord: a great mushroom walking on its roots (56 x 48; its roots on the bottom of the picture, facing
        /// right). A pale stalk with a glowing face, a broad violet cap spotted with glowing teal. 0 / 1 walking, 2 cap
        /// raised high (the slam coming), 3 cap slammed down to the floor, 4 cap swelling (spots blazing), 5 puffing
        /// spores. Its spore pod (two pictures: the pod throbs) and the glowing spore it breathes out.
        /// </summary>
        static void MycelordArt()
        {
            Color32 ol = C(24, 18, 34);
            Color32 cap = C(96, 62, 128), capL = C(134, 94, 168), capD = C(66, 40, 92), gill = C(206, 186, 158), gillD = C(160, 140, 118),
                    stalk = C(218, 208, 184), stalkD = C(172, 160, 138), root = C(118, 94, 78), rootD = C(84, 66, 56),
                    glow = C(120, 255, 214), glowL = C(220, 255, 240), eye = C(150, 255, 200), mouth = C(60, 40, 60);
            for (int f = 0; f < 6; f++)
            {
                var p = new Px(56, 48);
                bool raised = f == 2, slammed = f == 3, swell = f == 4;
                float capY = raised ? 30f : slammed ? 3f : 24f;          // the underside of the cap
                float rx = swell ? 27f : slammed ? 27.5f : 25.5f, ry = swell ? 17f : slammed ? 14f : 15.5f;
                // roots: four legs from the foot of the stalk, splayed; walking, they take turns
                if (!slammed)
                {
                    int sh = f == 1 ? 2 : 0;
                    foreach (var (fx, lift) in new[] { (15, f == 1 ? 2 : 0), (21, f == 0 ? 2 : 0), (35, f == 0 ? 2 : 0), (41, f == 1 ? 2 : 0) })
                    {
                        p.Line(28, 9, fx + (fx < 28 ? -sh : sh), lift, rootD);
                        p.Line(28, 10, fx + 1 + (fx < 28 ? -sh : sh), lift, root);
                        p.Line(27, 10, fx + (fx < 28 ? -sh : sh), lift + 1, root);
                    }
                    // the stalk: pale, a little wider at the foot
                    float top = capY + 1f;
                    for (int y = 5; y <= (int)top; y++)
                    {
                        float w = Mathf.Lerp(8f, 6f, (y - 5f) / Mathf.Max(1f, top - 5f));
                        p.Rect(Mathf.RoundToInt(28 - w), y, Mathf.RoundToInt(w * 2f), 1, stalk);
                        p.Rect(Mathf.RoundToInt(28 - w), y, 3, 1, stalkD);
                    }
                }
                // the gills under the cap: a pale rim, ribbed
                p.Ellipse(28f, capY + 1f, rx - 2f, 2.6f, gillD);
                p.Ellipse(28f, capY + 1.4f, rx - 4f, 1.6f, gill);
                for (int i = -4; i <= 4; i++) p.Line(28 + i * 5, (int)capY, 28 + i * 6, (int)capY + 2, gillD);
                // the cap: a dome over them (the top half of an ellipse), lit from the upper left
                for (int y = 0; y <= (int)ry; y++)
                {
                    float k = y / ry;
                    float hw = rx * Mathf.Sqrt(Mathf.Max(0f, 1f - k * k));
                    int y0 = Mathf.RoundToInt(capY + 2f + y);
                    p.Rect(Mathf.RoundToInt(28f - hw), y0, Mathf.RoundToInt(hw * 2f), 1, y < 2 ? capD : cap);
                    float lw = hw * 0.55f;
                    if (y > 3 && y < ry - 2) p.Rect(Mathf.RoundToInt(22f - lw * 0.7f), y0, Mathf.RoundToInt(lw), 1, capL);
                }
                p.Outline(ol);
                // after the outline: the glowing spots, the face
                foreach (var (sx, sy, sr) in new[] { (-17f, 0.25f, 2.4f), (-8f, 0.55f, 3f), (3f, 0.7f, 2.8f), (13f, 0.45f, 2.8f), (-2f, 0.25f, 1.7f), (20f, 0.2f, 1.6f), (-22f, 0.12f, 1.4f), (-4f, 0.85f, 1.6f) })
                {
                    float r = swell ? sr + 0.7f : sr;
                    float x = 28f + sx * rx / 25.5f, y = capY + 2f + sy * ry;
                    p.Disc(x, y, r, glow);
                    p.Disc(x - 0.5f, y + 0.5f, r * 0.45f, glowL);
                }
                if (!slammed)
                {
                    // a face on the stalk, just under the cap, looking right
                    int fy = (int)capY - 6;
                    p.Rect(30, fy, 2, 3, eye); p.Rect(35, fy, 2, 3, eye);
                    p.Rect(31, fy - 3, 5, 1, mouth);
                    if (raised || f == 5) p.Rect(32, fy - 4, 3, 1, mouth);
                }
                if (f == 5)
                    foreach (var (dx, dy) in new[] { (-14, 14), (-6, 17), (3, 15), (11, 18), (18, 13), (-20, 11) })
                    { int sy = (int)(capY + ry) + dy - 12; p.Set(28 + dx, sy, glow); p.Set(29 + dx, sy, glowL); p.Set(28 + dx, sy + 1, glow); }
                Save(p, $"Sprites/Bosses/mycelord_{f}", new Vector2(0.5f, 0f));
            }
            // a spore pod (the Mycelord lobs them; a puffshroom grows out): a violet pod with a glowing seam.
            // Frame 1: it bulges and the seam blazes.
            for (int f = 0; f < 2; f++)
            {
                var g = new Px(14, 14);
                float b = f == 1 ? 0.7f : 0f;
                g.Ellipse(7f, 5.5f, 5f + b, 5f + b, C(70, 44, 96));
                g.Ellipse(6.5f, 6.2f, 4f + b, 4f + b, C(108, 72, 140));
                g.Disc(5f, 8f, 1.2f, C(150, 112, 184));
                g.Line(7, 2, 7, 10, f == 1 ? C(200, 255, 230) : C(120, 255, 214));
                g.Rect(5, 0, 5, 1, C(84, 66, 56));
                g.Outline(C(24, 18, 34));
                Save(g, $"Sprites/Enemies/sporepod_{f}", new Vector2(0.5f, 1f / 14f));
            }
            {
                var m = new Px(8, 8);
                m.Disc(4f, 4f, 3.4f, C(120, 255, 214, 150)); m.Disc(4f, 4f, 2.2f, C(170, 255, 226)); m.Disc(3.6f, 4.4f, 1f, C(240, 255, 250));
                Save(m, "Sprites/Bosses/sporemote", PCenter);
            }
        }

        /// <summary>
        /// Thunderhorn: a great storm ram (48 x 40; it stands on the bottom of the picture, facing right). A thick
        /// fleece, a dark face, great curled horns that crackle. 0 / 1 standing, 2 rearing (horns crackling), 3 head
        /// low, 4 tossing (head flung up), 5 in a bound (legs tucked), 6 drained (head hung). Its bolt (one tile of
        /// it, stretched to the height of the hall) and the mark on the floor where one will fall.
        /// </summary>
        static void ThunderhornArt()
        {
            Color32 ol = C(26, 26, 34);
            Color32 wool = C(218, 210, 194), woolD = C(170, 160, 146), woolL = C(244, 238, 226), face = C(84, 90, 106), faceL = C(118, 126, 142),
                    horn = C(206, 176, 116), hornD = C(150, 120, 74), hoof = C(40, 36, 40), legC = C(70, 72, 84), spark = C(255, 240, 120), eyeC = C(255, 220, 90);
            for (int f = 0; f < 7; f++)
            {
                var p = new Px(48, 40);
                bool tuck = f == 5, rear = f == 2, hung = f == 6;
                int bodyY = tuck ? 16 : hung ? 13 : 15;
                // legs (behind the body): four, hooves at the bottom; tucked up in a bound, the front pair raised when it rears
                foreach (int lx in new[] { 11, 17, 28, 34 })
                {
                    bool front = lx > 24;
                    int top = bodyY - 2, bot = tuck ? bodyY - 6 : rear && front ? bodyY - 4 : 1;
                    if (f == 1 && (lx == 17 || lx == 34)) bot = 2;
                    p.Rect(lx, bot, 3, top - bot + 1, legC);
                    p.Rect(lx, bot, 3, 2, hoof);
                }
                // the fleece
                p.Ellipse(22f, bodyY + 3f, 15f, 9f, woolD);
                p.Ellipse(22f, bodyY + 4f, 14f, 8f, wool);
                for (int i = 0; i < 14; i++) { int cx = 10 + (i * 7) % 24, cy = bodyY + 1 + (i * 5) % 11; p.Disc(cx, cy, 1.5f, (i % 3 == 0) ? woolL : woolD); }
                // the head and its horns
                Vector2 h = f == 3 ? new Vector2(40, bodyY - 2) : f == 4 ? new Vector2(39, bodyY + 15) : rear ? new Vector2(38, bodyY + 13) : hung ? new Vector2(40, bodyY - 4) : new Vector2(38, bodyY + 8);
                p.Ellipse(h.x - 3f, h.y - 2f, 4f, 5f, woolD);                      // the neck
                p.Ellipse(h.x + 1f, h.y, 4.5f, 3.6f, face);
                p.Ellipse(h.x + 4.5f, h.y - 1.5f, 2.6f, 2.2f, faceL);               // muzzle
                // a great curl of horn at the side of its head
                for (int a = 0; a < 300; a += 12)
                {
                    float r = 5.5f - a / 75f;
                    float ang = (a + 90) * Mathf.Deg2Rad;
                    p.Disc(h.x - 1.5f + Mathf.Cos(ang) * r, h.y + 2f + Mathf.Sin(ang) * r, 1.7f - a / 400f, a % 24 == 0 ? horn : hornD);
                }
                p.Outline(ol);
                // after the outline: the eye, sparks on the horns
                if (hung) p.Rect((int)h.x + 1, (int)h.y + 1, 2, 1, C(30, 30, 40));
                else p.Rect((int)h.x + 1, (int)h.y + 1, 2, 2, eyeC);
                if (rear || f == 4)
                    foreach (var (sx, sy) in new[] { (-6, 7), (-2, 9), (2, 8), (-8, 3), (4, 5) }) { p.Set((int)h.x + sx, (int)h.y + sy, spark); p.Set((int)h.x + sx + 1, (int)h.y + sy + 1, C(255, 255, 220)); }
                Save(p, $"Sprites/Bosses/thunderhorn_{f}", new Vector2(0.5f, 1f / 40f));
            }
            {
                // one tile of bolt: a jagged white-gold line (its foot at the bottom: stretched upwards)
                var b = new Px(12, 16);
                int x = 6;
                for (int y = 0; y < 16; y++)
                {
                    x = Mathf.Clamp(x + (y % 4 == 0 ? 2 : y % 4 == 2 ? -2 : 0), 3, 8);
                    b.Rect(x - 2, y, 5, 1, C(255, 230, 110, 200)); b.Rect(x - 1, y, 3, 1, C(255, 250, 200)); b.Set(x, y, C(255, 255, 255));
                }
                Save(b, "Sprites/Traps/lightning", new Vector2(0.5f, 0f));
                var m = new Px(20, 6);
                m.Ellipse(10f, 2.5f, 9.5f, 2.6f, C(255, 220, 90, 200)); m.Ellipse(10f, 2.5f, 7.5f, 1.4f, C(255, 250, 200, 160)); m.Ellipse(10f, 2.5f, 5f, 0.8f, C(0, 0, 0, 0));
                Save(m, "Sprites/Traps/lightning_mark", new Vector2(0.5f, 0.2f));
            }
        }

        /// <summary>
        /// The Rimecaller: a witch of ice in a long blue robe that ends in icicles, white hair streaming behind her,
        /// a crown of ice (40 x 56; the hem of her robe at the bottom of the picture, facing right). 0 / 1 floating,
        /// 2 pointing at the floor, 3 arms raised (the orb), 4 plunging, 5 kneeling, spent. Her ice spike, orb and
        /// the shards it breaks into.
        /// </summary>
        static void RimecallerArt()
        {
            Color32 ol = C(16, 24, 44);
            Color32 robe = C(64, 104, 168), robeD = C(40, 70, 124), robeL = C(118, 166, 222), hem = C(170, 220, 255),
                    skinC = C(160, 192, 220), hair = C(236, 246, 255), hairD = C(176, 200, 226), crown = C(170, 228, 255), glow = C(140, 240, 255), glowL = C(230, 255, 255);
            for (int f = 0; f < 6; f++)
            {
                var p = new Px(40, 56);
                bool kneel = f == 5, plunge = f == 4;
                int top = kneel ? 26 : 36;                         // the shoulders
                int hemY = 1;
                // her hair streams out behind her (to the left), down her back
                int hx = 20, hy = top + 6;
                for (int i = 0; i < 6; i++) p.Ellipse(hx - 3 - i * 1.6f, hy - 3 - i * (plunge ? 0.2f : 2.6f) + (plunge ? i * 1.6f : 0f), 3.2f - i * 0.25f, 2.4f, i % 2 == 0 ? hair : hairD);
                // the robe: narrow at the shoulders, wide at the hem, the hem in icicles
                int wTop = 7, wHem = kneel ? 15 : plunge ? 9 : 13;
                for (int y = hemY + 3; y <= top; y++)
                {
                    float k = (y - hemY) / (float)(top - hemY);
                    int hw = Mathf.RoundToInt(Mathf.Lerp(wHem, wTop, k));
                    int sway = f == 1 ? Mathf.RoundToInt((1f - k) * 2f) : 0;
                    p.Rect(20 - hw + sway, y, hw * 2, 1, robe);
                    p.Rect(20 + sway, y, Mathf.Max(1, hw / 2), 1, robeL);
                    p.Set(20 - hw + sway, y, robeD);
                }
                for (int x = 20 - wHem + 1; x < 20 + wHem; x += 3)
                {
                    int len = 2 + ((x * 7) % 3);
                    for (int i = 0; i < len; i++) p.Set(x + (f == 1 ? 1 : 0), hemY + 3 - i, i == 0 ? hem : C(210, 240, 255));
                }
                p.Rect(14, top - 4, 12, 2, robeD);               // a sash of darker cloth
                // arms
                if (f == 2) { p.Line(24, top - 1, 33, top - 14, robe); p.Line(25, top - 1, 34, top - 14, robe); }
                else if (f == 3) { foreach (int ax in new[] { 15, 25 }) { p.Line(ax, top - 1, ax + (ax < 20 ? -1 : 1), top + 12, robe); p.Line(ax + 1, top - 1, ax + 1 + (ax < 20 ? -1 : 1), top + 12, robe); } }
                else if (plunge) { p.Line(14, top - 1, 12, top - 12, robe); p.Line(26, top - 1, 28, top - 12, robe); }
                else if (kneel) { p.Line(14, top - 1, 9, 2, robe); p.Line(26, top - 1, 31, 2, robe); p.Line(27, top - 1, 32, 2, robe); }
                else { p.Line(14, top - 1, 11, top - 12, robe); p.Line(26, top - 1, 30, top - 11, robe); p.Line(27, top - 1, 31, top - 11, robe); }
                // the head, the crown of ice
                p.Ellipse(hx - 1.5f, hy + 1.5f, 4.6f, 5.2f, hair);       // her hair, behind her head
                p.Ellipse(hx + 1.8f, hy + 0.5f, 3.4f, 4.2f, skinC);       // her face, turned to the right
                p.Rect(hx - 2, hy + 4, 6, 2, hair);                         // the hair over her brow
                p.Set(hx + 5, hy, skinC);                                   // the tip of her nose
                foreach (var (cx, ch) in new[] { (hx - 3, 4), (hx, 6), (hx + 3, 4) }) for (int i = 0; i < ch; i++) p.Set(cx, hy + 5 + i, i == ch - 1 ? glowL : crown);
                p.Outline(ol);
                // after the outline: the eyes, the cold light in her hands
                if (kneel) p.Rect(hx + 2, hy + 1, 3, 1, C(60, 90, 130));
                else { p.Rect(hx + 2, hy + 1, 2, 1, glow); p.Set(hx + 4, hy + 2, glowL); }
                p.Rect(hx + 2, hy - 2, 2, 1, C(70, 100, 140));             // her mouth
                if (f == 2) { p.Disc(34f, top - 15f, 2.2f, glow); p.Set(34, top - 15, glowL); }
                if (f == 3) { p.Disc(14f, top + 13f, 1.8f, glow); p.Disc(26f, top + 13f, 1.8f, glow); }
                if (f == 0 || f == 1) { p.Set(11, top - 13, glow); p.Set(31, top - 12, glow); }
                Save(p, $"Sprites/Bosses/rimecaller_{f}", new Vector2(0.5f, 1f / 56f));
            }
            // her ice spike (it grows up out of the floor: the picture is scaled from its foot)
            {
                var s = new Px(14, 28);
                for (int y = 0; y < 27; y++)
                {
                    float k = y / 27f;
                    int hw = Mathf.RoundToInt(Mathf.Lerp(6f, 0.5f, k));
                    s.Rect(7 - hw, y, hw * 2, 1, C(150, 210, 245));
                    s.Rect(7, y, Mathf.Max(1, hw / 2), 1, C(220, 245, 255));
                }
                s.Line(3, 2, 5, 12, C(110, 170, 220));
                s.Outline(C(30, 60, 100));
                Save(s, "Sprites/Traps/icespike", new Vector2(0.5f, 0f));
            }
            // the orb of ice, and its shards
            {
                var o = new Px(14, 14);
                o.Disc(7f, 7f, 5.6f, C(150, 210, 245)); o.Disc(6f, 8f, 3.4f, C(210, 240, 255)); o.Set(5, 10, C(255, 255, 255)); o.Set(4, 9, C(255, 255, 255));
                o.Line(8, 3, 11, 6, C(110, 170, 220));
                o.Outline(C(30, 60, 100));
                Save(o, "Sprites/Bosses/iceorb", PCenter);
                var sh = new Px(6, 6);
                sh.Line(1, 1, 4, 4, C(200, 240, 255)); sh.Line(1, 2, 3, 4, C(150, 210, 245)); sh.Set(4, 4, C(255, 255, 255));
                sh.Outline(C(30, 60, 100));
                Save(sh, "Sprites/Bosses/iceshard", PCenter);
            }
        }

        /// <summary>
        /// Cindermaw: a great furnace toad (64 x 44; it sits on the bottom of the picture, facing right). A squat
        /// charcoal body split by glowing cracks, two bulging eyes, a wide mouth and a throat sac that glows before it
        /// strikes. 0 sitting, 1 breathing (sac puffed), 2 throat aglow (the warning), 3 mouth wide, 4 leaping
        /// (legs out behind), 5 winded (flattened, eyes shut). Its tongue: one tile of it (stretched to length) and
        /// the sticky tip.
        /// </summary>
        static void CindermawArt()
        {
            Color32 ol = C(26, 16, 14);
            Color32 skin = C(78, 58, 50), skinD = C(50, 36, 32), skinL = C(118, 88, 72), belly = C(156, 112, 82),
                    crack = C(240, 120, 40), crackL = C(255, 206, 110), mouthC = C(110, 26, 20), eye = C(255, 196, 64), sacC = C(200, 110, 70);
            for (int f = 0; f < 6; f++)
            {
                var p = new Px(64, 44);
                bool leap = f == 4, flat = f == 5, open = f == 3;
                float ry = flat ? 10f : leap ? 11f : 13f, cy = flat ? 11f : leap ? 16f : 14f;
                float rx = leap ? 24f : 22f;
                // hind leg (folded at its side; stretched out behind in a leap), front leg
                if (leap) { p.Ellipse(8f, 9f, 9f, 3.5f, skinD); p.Ellipse(3f, 6f, 4f, 2f, skinD); }
                else { p.Ellipse(14f, 6f, 9f, 6f, skinD); p.Ellipse(9f, 2.5f, 6f, 2.2f, skinD); }
                p.Ellipse(leap ? 48f : 46f, leap ? 7f : 3.5f, 4f, 3f, skinD);
                // body, belly, the back
                p.Ellipse(29f, cy, rx, ry, skin);
                p.Ellipse(32f, cy - ry * 0.45f, rx * 0.8f, ry * 0.45f, belly);
                p.Ellipse(26f, cy + ry * 0.45f, rx * 0.75f, ry * 0.4f, skinD);
                foreach (var (wx, wy) in new[] { (12, 3), (20, 7), (30, 9), (24, 2), (16, 9) })
                    if (wy < ry) p.Disc(29f - rx + 6f + wx * 1.1f, cy + 2f + wy * 0.6f, 1.6f, skinL);      // warts
                // the throat sac under the jaw (puffed and glowing before a move)
                if (!leap)
                {
                    float sr2 = f == 1 ? 6f : f == 2 ? 7f : 4.5f;
                    Color32 sc = f == 2 ? crackL : f == 1 ? C(226, 140, 80) : sacC;
                    p.Ellipse(44f, cy - ry * 0.55f, sr2 + 1f, sr2 * 0.75f, sc);
                    if (f == 2) p.Ellipse(44f, cy - ry * 0.55f, sr2 - 2f, sr2 * 0.45f, C(255, 240, 190));
                }
                // the mouth: a wide line, or the jaws apart
                int my = Mathf.RoundToInt(cy - 1f);
                if (open)
                {
                    for (int x = 34; x < 52; x++) for (int y = my - 4; y <= my + 1; y++) if (y >= my - 4 + (x - 34) / 6) p.Set(x, y, mouthC);
                    p.Rect(40, my - 4, 10, 1, crack);           // coals glow in its throat
                    p.Rect(42, my - 3, 6, 1, crackL);
                }
                else p.Line(33, my, 51, my + 1, ol);
                // cracks of fire across its back
                Color32 cc = f == 2 ? crackL : crack;
                int top = Mathf.RoundToInt(cy + ry * 0.55f);
                p.Line(14, top - 2, 20, top + 2, cc); p.Line(20, top + 2, 24, top - 1, cc);
                p.Line(28, top + 3, 33, top, cc); p.Line(33, top, 36, top + 2, cc);
                p.Line(18, top - 6, 22, top - 4, cc);
                // the eyes: two bumps on top of the head
                foreach (int ex in new[] { 38, 46 })
                {
                    p.Disc(ex, cy + ry * 0.75f, 3.4f, skin);
                    if (flat) p.Line(ex - 2, (int)(cy + ry * 0.8f), ex + 2, (int)(cy + ry * 0.8f), ol);
                    else { p.Disc(ex + 0.5f, cy + ry * 0.8f, 2f, eye); p.Rect(ex, (int)(cy + ry * 0.8f) - 1, 1, 3, C(20, 10, 6)); }
                }
                p.Outline(ol);
                Save(p, $"Sprites/Bosses/cindermaw_{f}", new Vector2(0.5f, 1f / 44f));
            }
            {
                var t = new Px(16, 6);
                t.Rect(0, 1, 16, 4, C(214, 86, 96)); t.Rect(0, 3, 16, 1, C(244, 140, 140)); t.Rect(0, 1, 16, 1, C(160, 50, 64));
                Save(t, "Sprites/Bosses/cindermaw_tongue", PCenter);
                var k = new Px(10, 10);
                k.Disc(5f, 5f, 4.2f, C(214, 86, 96)); k.Disc(4.5f, 5.6f, 2.4f, C(244, 150, 150)); k.Set(3, 7, C(255, 230, 230));
                k.Outline(C(90, 20, 30));
                Save(k, "Sprites/Bosses/cindermaw_tip", PCenter);
            }
        }

        /// <summary>
        /// Mossfang: a great cobra grown over with moss (64 x 48; it lies on the ground at the bottom of the
        /// picture). 0 / 1 coiled and swaying, 2 reared back with its hood spread (the warning), 3 striking flat
        /// along the floor, 4 / 5 slithering, 6 reared up to spit.
        /// </summary>
        static void MossfangArt()
        {
            Color32 ol = C(18, 24, 14);
            Color32 body = C(74, 108, 56), bodyD = C(48, 72, 38), belly = C(206, 196, 136), scale = C(36, 54, 30), moss = C(130, 178, 76),
                    hoodIn = C(222, 172, 92), mouth = C(118, 24, 34), fang = C(250, 246, 226), eye = C(255, 214, 60), tongue = C(226, 52, 64);
            // (head x, head y, hood spread, mouth open, body: 0 coiled, 1 stretched flat, 2 slithering wave a, 3 wave b, head tilt up)
            var poses = new (float hx, float hy, float hood, bool open, int bodyKind, float tilt, bool tongueOut)[]
            {
                (46f, 33f, 1.0f, false, 0, 0f, false),
                (45f, 34.5f, 1.0f, false, 0, 0f, true),
                (37f, 39f, 1.4f, true, 0, 0.25f, false),
                (56f, 13f, 0.55f, true, 1, -0.1f, false),
                (51f, 21f, 0.5f, false, 2, 0f, true),
                (51f, 22f, 0.5f, false, 3, 0f, false),
                (43f, 41f, 1.2f, true, 0, 0.6f, false),
            };
            for (int f = 0; f < poses.Length; f++)
            {
                var ps = poses[f];
                var p = new Px(64, 48);
                Vector2 neckBase;
                // the body on the ground
                if (ps.bodyKind == 0)
                {
                    // coils piled up: a tail curling out to the left, three loops one on the other
                    Tube(p, Bez(new Vector2(2, 3), new Vector2(6, 2), new Vector2(10, 4)), 1.2f, 2.6f, body, belly, scale, moss, f);
                    p.Ellipse(20f, 6.5f, 15f, 5.5f, bodyD); p.Ellipse(20f, 7f, 14f, 4.6f, body);
                    p.Ellipse(21f, 11.5f, 12f, 4.5f, bodyD); p.Ellipse(21f, 12f, 11f, 3.8f, body);
                    p.Ellipse(22f, 16f, 8f, 3.6f, bodyD); p.Ellipse(22f, 16.4f, 7f, 3f, body);
                    for (int x = 8; x < 34; x += 4) { p.Set(x, 9, scale); p.Set(x + 2, 4, scale); if (x < 30) p.Set(x + 1, 14, scale); }
                    foreach (var (mx, my) in new[] { (10, 11), (14, 15), (25, 19), (30, 10), (17, 8), (33, 6) }) { p.Set(mx, my, moss); p.Set(mx + 1, my, moss); p.Set(mx, my + 1, moss); }
                    neckBase = new Vector2(27f, 15f);
                }
                else if (ps.bodyKind == 1)
                {
                    // stretched out flat behind the strike
                    Tube(p, Bez(new Vector2(1, 3), new Vector2(14, 6), new Vector2(34, 6)), 1.4f, 4.6f, body, belly, scale, moss, f);
                    neckBase = new Vector2(34f, 6.5f);
                }
                else
                {
                    // slithering: a wave along the floor
                    float ph = ps.bodyKind == 2 ? 0f : Mathf.PI;
                    var path = new Vector2[12];
                    for (int i = 0; i < path.Length; i++) { float x = 2 + i * 3f; path[i] = new Vector2(x, 5.2f + 2.2f * Mathf.Sin(i * 0.9f + ph) * (i / 11f)); }
                    Tube(p, path, 1.4f, 4.4f, body, belly, scale, moss, f);
                    neckBase = path[path.Length - 1];
                }
                Vector2 head = new Vector2(ps.hx, ps.hy);
                // the neck rises from the body to the head, curving back
                Vector2 ctrl = ps.bodyKind == 1 ? new Vector2((neckBase.x + head.x) * 0.5f, 9f) : new Vector2(neckBase.x - 4f, (neckBase.y + head.y) * 0.5f + 4f);
                var neck = Bez(neckBase, ctrl, head - new Vector2(2.5f, 0f));
                // the hood, seen from the side: the upper neck flattens and spreads out behind it into a long
                // leaf of skin - widest a little below the head, tapering to nothing at both ends. Drawn first, so the
                // neck (its pale belly stripe in front) stays over it; dark bands run across the spread skin.
                if (ps.hood > 0.7f)
                {
                    const float t0 = 0.3f, t1 = 0.97f;
                    float spread = 4f * ps.hood;
                    int n = 40;
                    for (int pass = 0; pass < 2; pass++)
                        for (int i = 0; i <= n; i++)
                        {
                            float u = i / (float)n, tt = Mathf.Lerp(t0, t1, u);
                            float fi = tt * (neck.Length - 1);
                            int k = Mathf.Min(Mathf.FloorToInt(fi), neck.Length - 2);
                            Vector2 c = Vector2.Lerp(neck[k], neck[k + 1], fi - k), d = (neck[k + 1] - neck[k]).normalized;
                            var back = new Vector2(-d.y, d.x);                       // (the side away from the belly)
                            float w = spread * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.8f)), 0.9f);
                            float r = 3.2f + w * 0.55f;
                            Vector2 o = c + back * (w * 0.75f);
                            p.Disc(o.x, o.y, pass == 0 ? r : r - 1.1f, pass == 0 ? bodyD : body);
                        }
                    // bands across the spread skin, and its paler edge
                    for (int i = 4; i < n - 3; i += 6)
                    {
                        float u = i / (float)n, tt = Mathf.Lerp(t0, t1, u);
                        float fi = tt * (neck.Length - 1);
                        int k = Mathf.Min(Mathf.FloorToInt(fi), neck.Length - 2);
                        Vector2 c = Vector2.Lerp(neck[k], neck[k + 1], fi - k), d = (neck[k + 1] - neck[k]).normalized;
                        var back = new Vector2(-d.y, d.x);
                        float w = spread * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.8f)), 0.9f);
                        for (float s = 2.5f; s < 2.5f + w * 1.3f; s += 0.5f)
                        {
                            var q = c + back * s;
                            p.Set(Mathf.RoundToInt(q.x), Mathf.RoundToInt(q.y), scale);
                        }
                        var e = c + back * (2.2f + w * 1.3f);
                        p.Set(Mathf.RoundToInt(e.x), Mathf.RoundToInt(e.y), hoodIn);
                        if (i % 12 == 4) { p.Set(Mathf.RoundToInt(e.x - back.x), Mathf.RoundToInt(e.y - back.y), moss); }
                    }
                }
                Tube(p, neck, ps.bodyKind == 1 ? 4.2f : 4.6f, 3.6f, body, belly, scale, moss, f + 9);
                // the head: a blunt wedge, the snout out front
                float t = ps.tilt;
                p.Ellipse(head.x, head.y, 5.5f, 3.6f, body);
                p.Ellipse(head.x + 3.5f, head.y + t * 2f, 3.2f, 2.6f, body);
                p.Ellipse(head.x + 0.5f, head.y + 2f, 4.5f, 1.6f, bodyD);           // brow
                if (ps.open)
                {
                    // jaws apart: the lower one drops, two long fangs
                    int mx0 = (int)head.x - 1, my = (int)(head.y - 1 + t * 3f);
                    for (int x = mx0; x < mx0 + 9; x++) for (int y = my - 3; y < my + (x - mx0) / 4; y++) p.Set(x, y, mouth);
                    p.Ellipse(head.x + 2.5f, head.y - 4.6f + t * 2f, 4.6f, 1.6f, belly);    // lower jaw
                    p.Rect(mx0 + 6, my - 2, 1, 3, fang); p.Rect(mx0 + 7, my - 2, 1, 2, fang);
                    p.Rect(mx0 + 2, my - 2, 1, 2, fang);
                }
                else
                {
                    p.Line((int)head.x - 1, (int)head.y - 1, (int)head.x + 6, (int)(head.y - 1 + t * 2f), bodyD);      // the line of the mouth
                    p.Ellipse(head.x + 1f, head.y - 2.2f, 4.5f, 1.2f, belly);
                }
                if (ps.tongueOut)
                {
                    int tx = (int)head.x + 7, ty = (int)head.y - 1;
                    p.Rect(tx, ty, 3, 1, tongue); p.Set(tx + 3, ty + 1, tongue); p.Set(tx + 3, ty - 1, tongue);
                }
                p.Outline(ol);
                p = AutoShade(p);
                // the eye, after the shading: a gold slit
                p.Rect((int)head.x + 1, (int)head.y + 1, 2, 2, eye); p.Set((int)head.x + 2, (int)head.y + 1, C(20, 16, 10)); p.Set((int)head.x + 2, (int)head.y + 2, C(20, 16, 10));
                Save(p, $"Sprites/Bosses/mossfang_{f}", new Vector2(0.5f, 1f / 48f));
            }

            // a clutch of snake eggs (Mossfang lays them; a snake hatches): three leathery eggs, speckled green.
            // Frame 1: they bulge, and a crack runs across the top one.
            for (int f = 0; f < 2; f++)
            {
                var g = new Px(16, 12);
                Color32 shell = C(232, 226, 196), shellD = C(196, 186, 150), speck = C(110, 150, 80);
                float bulge = f == 1 ? 0.5f : 0f;
                g.Ellipse(4.5f, 4f, 3.4f + bulge, 3f, shellD); g.Ellipse(4.2f, 4.4f, 2.8f + bulge, 2.4f, shell);
                g.Ellipse(11.5f, 4f, 3.4f, 3f + bulge, shellD); g.Ellipse(11.2f, 4.4f, 2.8f, 2.4f + bulge, shell);
                g.Ellipse(8f, 7.5f, 3.2f + bulge, 3f + bulge, shellD); g.Ellipse(7.7f, 7.9f, 2.6f + bulge, 2.4f + bulge, shell);
                foreach (var (sx, sy) in new[] { (3, 5), (5, 3), (10, 4), (12, 5), (7, 8), (9, 7), (8, 9) }) g.Set(sx, sy, speck);
                if (f == 1) { g.Set(6, 9, C(70, 60, 40)); g.Set(7, 8, C(70, 60, 40)); g.Set(8, 9, C(70, 60, 40)); g.Set(9, 8, C(70, 60, 40)); }
                g.Outline(C(40, 44, 26));
                Save(g, $"Sprites/Enemies/snakeegg_{f}", new Vector2(0.5f, 1f / 12f));
            }

            // a glob of venom (lobbed: it falls), and the puddle it leaves on the floor
            {
                var g = new Px(8, 8);
                g.Disc(4f, 4f, 3.2f, C(110, 200, 70)); g.Disc(3.4f, 4.6f, 1.6f, C(190, 250, 140)); g.Set(3, 5, C(255, 255, 230));
                g.Outline(C(30, 60, 20));
                Save(g, "Sprites/Bosses/venomglob", PCenter);
                var d = new Px(26, 6);
                d.Ellipse(13f, 1.6f, 12.4f, 1.8f, C(80, 160, 56)); d.Ellipse(12f, 2f, 9f, 1.2f, C(130, 220, 90));
                foreach (var (bx, by) in new[] { (6, 3), (15, 3), (20, 2) }) { d.Set(bx, by, C(200, 255, 160)); d.Set(bx, by + 1, C(150, 230, 110)); }
                d.Outline(C(30, 60, 20));
                Save(d, "Sprites/Traps/venompuddle", new Vector2(0.5f, 0f));
            }
        }

        /// <summary>The late bosses' achievements: Mossfang's, a cobra's head under its spread hood (24 px).</summary>
        static void LateBossAchievementArt()
        {
            var v = new Px(24, 24);
            v.Rect(0, 0, 24, 24, C(20, 34, 18));
            v.Ellipse(12f, 12f, 8f, 10f, C(48, 72, 38)); v.Ellipse(12f, 11.5f, 6.4f, 8.4f, C(222, 172, 92));
            v.Disc(9f, 13f, 1.2f, C(60, 40, 30)); v.Disc(15f, 13f, 1.2f, C(60, 40, 30));
            v.Ellipse(12f, 7f, 3.6f, 4.6f, C(74, 108, 56));
            v.Rect(10, 8, 1, 2, C(255, 214, 60)); v.Rect(14, 8, 1, 2, C(255, 214, 60));
            v.Rect(11, 2, 1, 2, C(250, 246, 226)); v.Rect(13, 2, 1, 2, C(250, 246, 226));
            v.Rect(12, 0, 1, 3, C(226, 52, 64));
            Save(v, "UI/ach_" + "boss_mossfang", PCenter);

            // Cindermaw's: a toad's head with its tongue out, cracks of fire on its brow
            var w = new Px(24, 24);
            w.Rect(0, 0, 24, 24, C(40, 18, 14));
            w.Ellipse(12f, 10f, 10f, 7f, C(78, 58, 50)); w.Ellipse(12f, 7f, 8f, 3f, C(156, 112, 82));
            w.Disc(7f, 16f, 3f, C(78, 58, 50)); w.Disc(17f, 16f, 3f, C(78, 58, 50));
            w.Disc(7f, 16.5f, 1.6f, C(255, 196, 64)); w.Disc(17f, 16.5f, 1.6f, C(255, 196, 64));
            w.Line(4, 10, 20, 10, C(110, 26, 20));
            w.Rect(11, 2, 3, 8, C(214, 86, 96)); w.Disc(12.5f, 2.5f, 2.2f, C(244, 150, 150));
            w.Line(8, 13, 11, 12, C(240, 120, 40)); w.Line(13, 12, 16, 13, C(240, 120, 40));
            Save(w, "UI/ach_" + "boss_cindermaw", PCenter);

            // the Rimecaller's: her face under a crown of ice, white hair to either side
            var r = new Px(24, 24);
            r.Rect(0, 0, 24, 24, C(16, 26, 50));
            r.Ellipse(12f, 9f, 9f, 9f, C(236, 246, 255));
            r.Disc(12f, 11f, 5.4f, C(214, 232, 244));
            r.Ellipse(12f, 15f, 5.6f, 2f, C(236, 246, 255));
            r.Set(10, 11, C(140, 240, 255)); r.Set(14, 11, C(140, 240, 255));
            foreach (var (cx, ch) in new[] { (8, 3), (12, 5), (16, 3) }) for (int i = 0; i < ch; i++) r.Set(cx, 17 + i, i == ch - 1 ? C(230, 255, 255) : C(170, 228, 255));
            r.Rect(5, 0, 14, 3, C(64, 104, 168));
            Save(r, "UI/ach_" + "boss_rimecaller", PCenter);

            // Thunderhorn's: a ram's head between two curled horns, a bolt between them
            var t = new Px(24, 24);
            t.Rect(0, 0, 24, 24, C(28, 38, 70));
            t.Line(12, 23, 10, 17, C(255, 240, 120)); t.Line(10, 17, 13, 14, C(255, 240, 120));
            foreach (int sx in new[] { -1, 1 })
                for (int a = 0; a < 300; a += 15) { float rr = 5f - a / 80f, ang = (a + 90) * Mathf.Deg2Rad; t.Disc(12 + sx * 6 + Mathf.Cos(ang) * rr * sx, 12 + Mathf.Sin(ang) * rr, 1.4f, C(206, 176, 116)); }
            t.Ellipse(12f, 8f, 4f, 6f, C(84, 90, 106)); t.Ellipse(12f, 4f, 3f, 2f, C(118, 126, 142));
            t.Set(10, 10, C(255, 220, 90)); t.Set(14, 10, C(255, 220, 90));
            Save(t, "UI/ach_" + "boss_thunderhorn", PCenter);

            // the Mycelord's: a broad violet cap with glowing spots, over a pale stalk
            var m = new Px(24, 24);
            m.Rect(0, 0, 24, 24, C(22, 18, 40));
            m.Rect(9, 2, 6, 9, C(218, 208, 184)); m.Rect(9, 2, 2, 9, C(172, 160, 138));
            m.Ellipse(12f, 13f, 11f, 6f, C(66, 40, 92)); m.Ellipse(12f, 13.5f, 10f, 5f, C(108, 72, 140));
            m.Ellipse(12f, 10f, 9f, 1.2f, C(206, 186, 158));
            foreach (var (sx, sy) in new[] { (6, 14), (12, 16), (17, 13), (9, 12) }) m.Disc(sx, sy, 1.4f, C(120, 255, 214));
            m.Set(13, 7, C(150, 255, 200)); m.Set(15, 7, C(150, 255, 200));
            Save(m, "UI/ach_" + "boss_mycelord", PCenter);

            // the Foreman's: an iron head with a glowing visor over a furnace window
            var fm = new Px(24, 24);
            fm.Rect(0, 0, 24, 24, C(40, 30, 22));
            fm.Ellipse(12f, 9f, 9f, 8f, C(62, 62, 70)); fm.Ellipse(12f, 9.5f, 8f, 7f, C(96, 98, 106));
            fm.Rect(7, 5, 10, 6, C(50, 30, 24)); fm.Rect(8, 6, 8, 4, C(255, 150, 60)); fm.Rect(10, 5, 1, 6, C(50, 30, 24)); fm.Rect(13, 5, 1, 6, C(50, 30, 24));
            fm.Ellipse(12f, 18f, 5f, 3.6f, C(96, 98, 106)); fm.Rect(10, 18, 5, 1, C(255, 190, 80));
            Save(fm, "UI/ach_" + "boss_foreman", PCenter);

            // the Tomb King's: his gilded mask under the striped headdress
            var tk = new Px(24, 24);
            tk.Rect(0, 0, 24, 24, C(46, 34, 22));
            for (int y = 0; y < 18; y++) { int hw = y < 12 ? 9 : 9 - (y - 12); tk.Rect(12 - hw, 4 + y, hw * 2, 1, y % 2 == 0 ? C(236, 190, 70) : C(44, 72, 150)); }
            tk.Ellipse(12f, 12f, 5f, 6f, C(236, 190, 70)); tk.Ellipse(12f, 12f, 4f, 5f, C(250, 214, 110));
            tk.Rect(9, 13, 2, 1, C(130, 240, 255)); tk.Rect(13, 13, 2, 1, C(130, 240, 255));
            tk.Rect(11, 3, 2, 4, C(168, 122, 40));
            Save(tk, "UI/ach_" + "boss_tomb_king", PCenter);

            // the Cantor's: its stone head over the open hollow of crystal in its chest
            var ca = new Px(24, 24);
            ca.Rect(0, 0, 24, 24, C(26, 28, 54));
            ca.Ellipse(12f, 10f, 10f, 9f, C(84, 68, 62));
            ca.Ellipse(12f, 9f, 6f, 5.5f, C(168, 150, 136));
            ca.Ellipse(12f, 9f, 5f, 4.5f, C(30, 18, 32));
            foreach (var (cx, cy, cr) in new[] { (10.5f, 8f, 1.6f), (13.5f, 10f, 1.8f), (12f, 11.5f, 1.2f) }) ca.Disc(cx, cy, cr, C(168, 98, 228));
            ca.Disc(12f, 9f, 1.2f, C(255, 150, 244));
            ca.Ellipse(12f, 19f, 4.5f, 3.5f, C(84, 68, 62)); ca.Rect(10, 19, 1, 1, C(255, 176, 255)); ca.Rect(13, 19, 1, 1, C(255, 176, 255));
            Save(ca, "UI/ach_" + "boss_cantor", PCenter);

            // the Kraken's: a coral-red mantle over two golden eyes, arms curling below
            var kr = new Px(24, 24);
            kr.Rect(0, 0, 24, 24, C(16, 40, 64));
            kr.Ellipse(12f, 14f, 8f, 7.5f, C(132, 42, 60)); kr.Ellipse(12f, 14.5f, 7f, 6.5f, C(198, 72, 80)); kr.Ellipse(10f, 17f, 3.5f, 2f, C(238, 124, 118));
            foreach (var ex in new[] { 9f, 15f }) { kr.Ellipse(ex, 9f, 2.2f, 2f, C(255, 214, 90)); kr.Rect((int)ex - 1, 9, 3, 1, C(28, 16, 18)); }
            foreach (var ax in new[] { 4, 9, 15, 20 }) { kr.Line(ax, 5, ax + (ax < 12 ? -2 : 2), 1, C(198, 72, 80)); kr.Line(ax + 1, 5, ax + 1 + (ax < 12 ? -2 : 2), 1, C(132, 42, 60)); }
            Save(kr, "UI/ach_" + "boss_kraken", PCenter);
        }
    }
}
