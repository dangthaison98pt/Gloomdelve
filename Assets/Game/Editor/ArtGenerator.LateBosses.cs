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
        }
    }
}
