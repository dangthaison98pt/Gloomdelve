using System;
using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// The Challenge list's rows: one banner for each area (350 x 31, shown at twice its size behind a boss's name),
    /// so that a row says at a glance which area its boss guards. Each is the area's own colours, darker in the
    /// middle where the name goes, with that area's things at its two ends - webs and vines, cracks of lava, storm
    /// clouds, icicles, glowing mushrooms, gears, glyphs, crystals, waves, the gold of the last hall. And the
    /// chevron that points at the row in focus. First versions only: every file is the user's from then on.
    /// </summary>
    public static partial class ArtGenerator
    {
        const int BW = 350, BH = 31;

        static Color32 Mix(Color32 a, Color32 b, float t) => Color32.Lerp(a, b, Mathf.Clamp01(t));

        /// <summary>The ground of a banner: a gradient from 'bottom' to 'top', a little grain, darker in the middle
        /// (where the name is written), a dark rim and a thin line of 'edge' just inside it.</summary>
        static Px BannerBase(Color32 top, Color32 bottom, Color32 edge, int seed)
        {
            var p = new Px(BW, BH);
            for (int y = 0; y < BH; y++)
                for (int x = 0; x < BW; x++)
                {
                    var c = Mix(bottom, top, y / (float)(BH - 1));
                    // the middle third is shaded, smoothly, so the name reads
                    float mid = 1f - Mathf.Abs(x - BW * 0.5f) / (BW * 0.5f);
                    c = Mix(c, C(8, 8, 14), Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((mid - 0.25f) / 0.5f)) * 0.45f);
                    if (N(x, y + seed * 97, 3) < 0.06f) c = Mix(c, C(0, 0, 0), 0.18f);
                    else if (N(x, y + seed * 97, 5) < 0.05f) c = Mix(c, C(255, 255, 255), 0.06f);
                    p.Set(x, y, c);
                }
            var rim = C(10, 8, 14);
            p.Rect(0, 0, BW, 1, rim); p.Rect(0, BH - 1, BW, 1, rim); p.Rect(0, 0, 1, BH, rim); p.Rect(BW - 1, 0, 1, BH, rim);
            p.Rect(1, BH - 2, BW - 2, 1, edge); p.Rect(1, 1, BW - 2, 1, Mix(edge, rim, 0.45f));
            p.Rect(1, 1, 1, BH - 2, Mix(edge, rim, 0.3f)); p.Rect(BW - 2, 1, 1, BH - 2, Mix(edge, rim, 0.3f));
            return p;
        }

        /// <summary>Both ends of a banner: 'draw' is called with x running from the end inwards (0 at the rim) and a
        /// function that turns that into a column on the left end or on the right end.</summary>
        static void BothEnds(Action<Func<int, int>, bool> draw)
        {
            draw(x => x, false);
            draw(x => BW - 1 - x, true);
        }

        static void ChallengeBannerArt()
        {
            // Mossroot: a mossy cave - vines hanging from the top, grass and little mushrooms below, a web in a corner
            {
                var p = BannerBase(C(48, 62, 40), C(26, 34, 22), C(116, 160, 74), 1);
                BothEnds((X, right) =>
                {
                    // a fringe of moss along the top
                    for (int mx = 2; mx < (right ? 96 : 52); mx++)
                    {
                        int h = 2 + (int)(N(mx, 3, 11) * 3f);
                        for (int i = 0; i < h; i++) p.Set(X(mx), BH - 3 - i, i == h - 1 ? C(60, 100, 40) : C(84, 136, 54));
                    }
                    // thick vines hanging from it, leaves on them
                    foreach (var (vx, len) in new[] { (5, 17), (12, 10), (20, 21), (29, 8), (42, 15), (55, 9), (70, 13), (86, 6) })
                    {
                        if (!right && vx > 30) continue;
                        for (int i = 0; i < len; i++)
                        {
                            int x = X(vx + (int)(Mathf.Sin(i * 0.5f) * 1.2f));
                            p.Set(x, BH - 3 - i, C(70, 112, 44)); p.Set(x + 1, BH - 3 - i, C(46, 80, 32));
                            if (i % 4 == 2) { p.Set(x - 1, BH - 3 - i, C(140, 196, 84)); p.Set(x - 2, BH - 2 - i, C(110, 170, 66)); }
                            if (i % 4 == 0 && i > 0) { p.Set(x + 2, BH - 3 - i, C(140, 196, 84)); p.Set(x + 3, BH - 2 - i, C(110, 170, 66)); }
                        }
                    }
                    for (int gx = 3; gx < (right ? 70 : 34); gx += 3)
                    {
                        int h = 2 + (gx * 7) % 4;
                        for (int i = 0; i < h; i++) p.Set(X(gx + (i == h - 1 ? 1 : 0)), 2 + i, i == h - 1 ? C(140, 196, 82) : C(80, 126, 52));
                    }
                    if (right)
                    {
                        foreach (var mx in new[] { 18, 30, 46 })
                        {
                            p.Rect(X(mx), 2, 2, 5, C(214, 200, 170));
                            p.Ellipse(X(mx) + 0.5f, 7.5f, 3.6f, 2f, C(190, 70, 60));
                            p.Set(X(mx) - 1, 8, C(250, 230, 210)); p.Set(X(mx) + 2, 7, C(250, 230, 210));
                        }
                        // a web in the top corner
                        var web = C(210, 210, 220);
                        foreach (var (ex, ey) in new[] { (26, 0), (18, -9), (8, -15), (0, -18) }) p.Line(X(2), BH - 3, X(2 + ex), BH - 3 + ey, web);
                        foreach (int r in new[] { 7, 13, 19 })
                            for (int a = 0; a <= 90; a += 6) p.Set(X(2 + Mathf.RoundToInt(Mathf.Cos(a * Mathf.Deg2Rad) * r)), BH - 3 - Mathf.RoundToInt(Mathf.Sin(a * Mathf.Deg2Rad) * r * 0.75f), C(170, 170, 185));
                    }
                });
                Save(p, "UI/challenge_mossroot", PCenter);
            }
            // Emberdeep: a forge wall - rivets along the top, cracks of lava glowing along the bottom, embers in the air
            {
                var p = BannerBase(C(70, 40, 32), C(36, 20, 18), C(200, 110, 50), 2);
                for (int x = 10; x < BW - 8; x += 22) { p.Set(x, BH - 4, C(150, 120, 100)); p.Set(x + 1, BH - 4, C(90, 70, 60)); }
                BothEnds((X, right) =>
                {
                    int reach = right ? 90 : 60;
                    int y = 3;
                    for (int x = 2; x < reach; x++)
                    {
                        if (x % 6 == 0) y = 2 + (x * 13) % 4;
                        p.Set(X(x), y, C(255, 200, 80)); p.Set(X(x), y + 1, C(240, 110, 40));
                        if (x % 3 == 0) p.Set(X(x), y + 2, C(150, 60, 30));
                    }
                    foreach (var (bx, by) in new[] { (8, 9), (20, 6), (34, 11), (52, 8), (70, 12) })
                        if (bx < reach) { p.Line(X(bx), by, X(bx + 3), by + 4, C(200, 90, 40)); p.Set(X(bx + 3), by + 4, C(255, 180, 70)); }
                    foreach (var (ex, ey) in new[] { (12, 18), (27, 22), (45, 15), (63, 24), (80, 19) })
                        if (ex < reach) p.Set(X(ex), ey, C(255, 170, 60));
                    // a block of brick at the very end
                    for (int by = 4; by < BH - 4; by += 5) p.Rect(right ? BW - 9 : 2, by, 7, 1, C(30, 16, 14));
                });
                Save(p, "UI/challenge_emberdeep", PCenter);
            }
            // Sunfall: storm over the cliffs - heavy clouds at both ends, a bolt of lightning, streaks of rain
            {
                var p = BannerBase(C(70, 66, 120), C(38, 36, 72), C(170, 160, 230), 3);
                for (int x = 6; x < BW - 6; x += 7)
                    if (x < 90 || x > BW - 110) p.Line(x, 4 + (x * 5) % 9, x - 2, 4 + (x * 5) % 9 + 5, C(120, 120, 180));
                BothEnds((X, right) =>
                {
                    foreach (var (cx, cy, r) in new[] { (8f, 26f, 7f), (20f, 28f, 8f), (34f, 26f, 6f), (46f, 28f, 7f), (60f, 27f, 5f) })
                    {
                        if (!right && cx > 36f) continue;
                        p.Disc(X((int)cx), cy, r, C(96, 90, 140)); p.Disc(X((int)cx) + (right ? 1 : -1), cy + 1.5f, r * 0.6f, C(136, 130, 180));
                    }
                    if (right)
                    {
                        int x = 40, y = 20;
                        foreach (var (dx, dy) in new[] { (-4, -5), (3, -2), (-5, -6), (4, -3), (-3, -4) })
                        {
                            p.Line(X(x), y, X(x + dx), y + dy, C(255, 250, 200)); p.Line(X(x) + 1, y, X(x + dx) + 1, y + dy, C(200, 190, 255));
                            x += dx; y += dy;
                        }
                    }
                });
                Save(p, "UI/challenge_sunfall", PCenter);
            }
            // Frostdeep: icicles hanging from the top, drifts of snow along the bottom, frost on the rivets
            {
                var p = BannerBase(C(54, 80, 110), C(26, 40, 62), C(170, 220, 250), 4);
                BothEnds((X, right) =>
                {
                    int reach = right ? 100 : 60;
                    for (int ix = 4; ix < reach; ix += 5)
                    {
                        int len = 3 + (ix * 11) % 7;
                        for (int i = 0; i < len; i++) { p.Set(X(ix), BH - 3 - i, i == len - 1 ? C(250, 255, 255) : C(180, 225, 250)); if (i < len / 2) p.Set(X(ix + 1), BH - 3 - i, C(120, 180, 220)); }
                    }
                    p.Ellipse(X(right ? 26 : 14), 1f, right ? 26f : 14f, 5f, C(220, 236, 250));
                    p.Ellipse(X(right ? 58 : 34), 0.5f, right ? 14f : 8f, 3.5f, C(200, 224, 245));
                    for (int sx = 6; sx < reach; sx += 9) p.Set(X(sx), 10 + (sx * 7) % 12, C(240, 250, 255));
                });
                Save(p, "UI/challenge_frost", PCenter);
            }
            // Sporegloom: a dark wood of fungus - glowing mushrooms at the ends, spores drifting
            {
                var p = BannerBase(C(46, 34, 70), C(22, 16, 36), C(130, 240, 210), 5);
                BothEnds((X, right) =>
                {
                    foreach (var (mx, h, r) in new[] { (10, 10, 6f), (24, 6, 4f), (42, 14, 7f), (60, 8, 4.5f), (78, 11, 5.5f), (94, 5, 3f) })
                    {
                        if (!right && mx > 30) continue;
                        int x0 = X(mx);
                        // the glow it gives off
                        for (int a = 0; a < 360; a += 20) for (float rr = r + 1f; rr < r + 3.5f; rr += 1f) p.Set(x0 + Mathf.RoundToInt(Mathf.Cos(a * Mathf.Deg2Rad) * rr), 2 + h + Mathf.RoundToInt(Mathf.Sin(a * Mathf.Deg2Rad) * rr * 0.6f), C(40, 70, 80));
                        p.Rect(x0, 2, 2, h, C(214, 204, 184)); p.Rect(x0 + 1, 2, 1, h, C(170, 160, 140));
                        for (int a = 0; a <= 180; a += 6) p.Line(x0 + 1, 2 + h, x0 + 1 + Mathf.RoundToInt(Mathf.Cos(a * Mathf.Deg2Rad) * r), 2 + h + Mathf.RoundToInt(Mathf.Sin(a * Mathf.Deg2Rad) * r * 0.65f), C(110, 72, 166));
                        p.Line(x0 + 1 - (int)r, 2 + h, x0 + 1 + (int)r, 2 + h, C(70, 44, 110));
                        foreach (var (sx, sy) in new[] { (-2, 2), (2, 3), (0, 1), (3, 1) }) if (Mathf.Abs(sx) < r) p.Set(x0 + 1 + sx, 2 + h + sy, C(130, 255, 220));
                    }
                    foreach (var (sx, sy) in new[] { (14, 20), (30, 25), (48, 18), (66, 23), (84, 16), (96, 26) })
                        if (right || sx < 40) { p.Set(X(sx), sy, C(150, 255, 210)); p.Set(X(sx) + 1, sy, C(80, 180, 150)); }
                });
                Save(p, "UI/challenge_sporegloom", PCenter);
            }
            // Gearworks: brass plate - rivets along both edges, great gears turning half out of the ends
            {
                var p = BannerBase(C(84, 70, 46), C(44, 36, 26), C(220, 180, 100), 6);
                for (int x = 6; x < BW - 4; x += 12) { p.Set(x, BH - 4, C(230, 200, 140)); p.Set(x, 3, C(230, 200, 140)); p.Set(x + 1, BH - 5, C(60, 46, 30)); p.Set(x + 1, 2, C(60, 46, 30)); }
                BothEnds((X, right) =>
                {
                    foreach (var (gx, gy, r) in new[] { (6f, 15f, 11f), (right ? 30f : 22f, right ? 8f : 25f, right ? 7f : 5f) })
                    {
                        int cx = X((int)gx);
                        for (int a = 0; a < 360; a += 30) p.Disc(cx + Mathf.Cos(a * Mathf.Deg2Rad) * r, gy + Mathf.Sin(a * Mathf.Deg2Rad) * r, 1.6f, C(150, 120, 70));
                        p.Disc(cx, gy, r - 0.5f, C(120, 96, 56)); p.Disc(cx, gy, r * 0.35f, C(44, 36, 26)); p.Disc(cx - 1, gy + 1, r * 0.15f, C(200, 170, 110));
                    }
                    for (int i = 0; i < 6; i++) p.Line(X(40 + i * 4), 3, X(43 + i * 4), BH - 4, i % 2 == 0 ? C(70, 58, 38) : C(56, 46, 30));
                });
                Save(p, "UI/challenge_gearworks", PCenter);
            }
            // Sandsunk: a tomb wall - a band of blue and gold near the top, rows of glyphs at the ends, sand drifted in
            {
                var p = BannerBase(C(120, 92, 56), C(70, 50, 30), C(240, 200, 110), 7);
                for (int x = 2; x < BW - 2; x++) { p.Set(x, BH - 5, x % 6 < 3 ? C(50, 80, 150) : C(220, 180, 80)); p.Set(x, BH - 6, C(60, 44, 26)); }
                BothEnds((X, right) =>
                {
                    int reach = right ? 100 : 56;
                    for (int gx = 6; gx < reach; gx += 8)
                        for (int row = 0; row < 2; row++)
                        {
                            int y = 8 + row * 9, k = (gx * 3 + row * 5) % 4;
                            var g = C(60, 42, 24);
                            switch (k)
                            {
                                case 0: p.Rect(X(gx), y, 1, 5, g); p.Rect(X(gx) - 1, y + 4, 3, 1, g); break;          // a staff
                                case 1: p.Ellipse(X(gx), y + 2, 2f, 2f, g); p.Set(X(gx), y + 2, C(120, 92, 56)); break;  // an eye
                                case 2: p.Line(X(gx) - 2, y, X(gx), y + 4, g); p.Line(X(gx), y + 4, X(gx) + 2, y, g); break;   // a bird
                                default: p.Rect(X(gx) - 1, y + 1, 3, 3, g); p.Set(X(gx), y + 4, g); break;               // an ankh-ish mark
                            }
                        }
                    p.Ellipse(X(right ? 30 : 16), 0.5f, right ? 34f : 18f, 4f, C(214, 176, 112));
                });
                Save(p, "UI/challenge_sandsunk", PCenter);
            }
            // Geode: a hollow of crystal - clusters of crystal growing in from the ends, glints
            {
                var p = BannerBase(C(36, 40, 84), C(18, 20, 46), C(140, 220, 255), 8);
                BothEnds((X, right) =>
                {
                    foreach (var (cx, len, ang, w) in new[] { (7f, 24f, 80f, 4f), (16f, 17f, 58f, 3f), (3f, 14f, 105f, 2.6f), (24f, 11f, 70f, 2.2f), (38f, 19f, 72f, 3.2f), (50f, 12f, 55f, 2.4f), (64f, 9f, 85f, 1.8f), (78f, 14f, 68f, 2.4f) })
                    {
                        if (!right && cx > 20f) continue;
                        float a = (right ? 180f - ang : ang) * Mathf.Deg2Rad;
                        var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        float sx = X((int)cx);
                        for (int i = 0; i <= len; i++)
                        {
                            float t = i / len, r = Mathf.Lerp(w, 0.4f, t);
                            p.Disc(sx + d.x * i, 2 + d.y * i, r, t < 0.3f ? C(60, 120, 190) : t < 0.8f ? C(120, 210, 250) : C(220, 250, 255));
                        }
                    }
                    foreach (var (gx, gy) in new[] { (20, 22), (36, 14), (56, 24), (80, 18) })
                        if (right || gx < 30) { p.Set(X(gx), gy, C(255, 255, 255)); p.Set(X(gx) - 1, gy, C(150, 220, 255)); p.Set(X(gx) + 1, gy, C(150, 220, 255)); p.Set(X(gx), gy - 1, C(150, 220, 255)); p.Set(X(gx), gy + 1, C(150, 220, 255)); }
                });
                Save(p, "UI/challenge_geode", PCenter);
            }
            // Drowned Grotto: under the water - waves along the bottom, coral at the ends, bubbles rising
            {
                var p = BannerBase(C(26, 70, 86), C(12, 34, 48), C(110, 230, 220), 9);
                for (int x = 2; x < BW - 2; x++)
                {
                    int wy = 5 + Mathf.RoundToInt(Mathf.Sin(x * 0.18f) * 1.5f);
                    if (x < 110 || x > BW - 120) { p.Set(x, wy, C(110, 210, 220)); p.Set(x, wy - 1, C(40, 110, 130)); }
                }
                BothEnds((X, right) =>
                {
                    foreach (var (kx, kh) in new[] { (14, 20), (32, 14), (60, 22), (80, 12), (100, 17) })
                    {
                        if (!right && kx > 34) continue;
                        for (int i = 0; i < kh; i++) { int x = X(kx) + Mathf.RoundToInt(Mathf.Sin(i * 0.45f + kx) * 1.5f); p.Set(x, 2 + i, C(50, 140, 90)); p.Set(x + 1, 2 + i, C(30, 100, 66)); }
                    }
                    foreach (var (cx, h) in new[] { (8, 18), (24, 12), (46, 16), (70, 10) })
                    {
                        if (!right && cx > 30) continue;
                        int bx = X(cx);
                        p.Line(bx, 2, bx, 2 + h, C(230, 100, 110));
                        p.Line(bx, 2 + h / 2, bx + (right ? -4 : 4), 2 + h - 2, C(230, 100, 110));
                        p.Line(bx, 2 + h / 3, bx + (right ? 3 : -3), 2 + h / 2 + 2, C(200, 80, 96));
                        p.Set(bx, 2 + h, C(255, 170, 170));
                    }
                    foreach (var (bx, by, r) in new[] { (16f, 18f, 1.6f), (34f, 24f, 1.2f), (54f, 15f, 2f), (72f, 23f, 1.3f), (90f, 19f, 1f) })
                        if (right || bx < 40f) { int x = X((int)bx); p.Disc(x, by, r, C(150, 230, 240)); p.Disc(x, by, r - 0.8f, C(40, 100, 120)); p.Set(x - 1, (int)by + 1, C(240, 255, 255)); }
                });
                Save(p, "UI/challenge_grotto", PCenter);
            }
            // The Sunken Vault: black stone and gold - a trim of gold, and the Sunstone's light rising at the end
            {
                var p = BannerBase(C(44, 36, 30), C(20, 16, 14), C(255, 210, 110), 10);
                for (int x = 3; x < BW - 3; x++) if (x % 8 < 4) { p.Set(x, BH - 4, C(200, 160, 70)); p.Set(x, 3, C(200, 160, 70)); }
                BothEnds((X, right) =>
                {
                    int cx = X(right ? 26 : 14);
                    for (int a = 0; a < 180; a += 15)
                    {
                        float ang = a * Mathf.Deg2Rad;
                        p.Line(cx, 2, cx + Mathf.RoundToInt(Mathf.Cos(ang) * (right ? 22 : 12)), 2 + Mathf.RoundToInt(Mathf.Sin(ang) * (right ? 22 : 12)), C(150, 110, 50));
                    }
                    p.Disc(cx, 2f, right ? 7f : 4f, C(255, 200, 90)); p.Disc(cx, 2f, right ? 4f : 2f, C(255, 240, 190));
                });
                Save(p, "UI/challenge_vault", PCenter);
            }
            // the chevron that points at the row in focus
            {
                var c = new Px(7, 11);
                for (int i = 0; i < 6; i++) { c.Set(6 - i, 5 + i, C(255, 210, 110)); c.Set(6 - i, 5 - i, C(255, 210, 110)); if (i < 5) { c.Set(5 - i, 5 + i, C(200, 150, 60)); c.Set(5 - i, 5 - i, C(200, 150, 60)); } }
                Save(c, "UI/challenge_chevron", PCenter);
            }
        }
    }
}
