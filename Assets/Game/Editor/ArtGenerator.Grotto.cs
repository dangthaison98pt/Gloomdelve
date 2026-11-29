using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// Drowned Grotto: its three creatures (piranha, jellyfish, crab), the whirlpool, the Deepjaw (head, body, tail,
    /// fin) and its spout, the breath bubbles shown over a swimmer's head, the two things a shop sells for this place
    /// (Flippers, Diving Helm) and the Deepjaw's achievement. First versions only: every file is the user's from then on.
    /// All creatures face right in the art.
    /// </summary>
    public static partial class ArtGenerator
    {
        // Drowned Grotto: dark wet slate under a skin of green-blue weed, barnacled rock, pale coral spikes.
        static readonly Pal Grotto = new Pal
        {
            b = C(62, 84, 96), d = C(44, 62, 74), l = C(90, 116, 128), deep = C(24, 36, 46),
            top = C(52, 140, 118), topL = C(118, 206, 172), topD = C(30, 92, 84),
            rock = C(46, 56, 72), rockD = C(30, 38, 52), rockL = C(78, 92, 112), rockDeep = C(14, 20, 30),
            bg = C(20, 32, 42), bgD = C(14, 24, 32), bgL = C(30, 46, 58),
            wood = C(112, 96, 78), woodD = C(68, 56, 44), woodL = C(156, 136, 108),
            spike = C(236, 180, 170), spikeD = C(170, 110, 104), spikeL = C(255, 226, 216), spikeTip = C(255, 250, 240),
            style = 0
        };

        static void GrottoArt()
        {
            Color32 ol = C(16, 22, 30);

            // piranha: a squat fish, all jaw. 0 / 1 tail, 2 biting (jaw dropped)
            for (int f = 0; f < 3; f++)
            {
                var p = new Px(18, 12);
                Color32 scale = C(108, 126, 140), scaleD = C(70, 86, 100), red = C(226, 96, 72), fin = C(150, 60, 56), tooth = C(250, 246, 230);
                p.Ellipse(9f, 6f, 6.2f, 4.2f, scale);
                p.Ellipse(9f, 3.6f, 5f, 2f, red);
                p.Rect(4, 8, 7, 1, scaleD);
                int t = f == 1 ? 1 : 0;
                p.Rect(1, 4 + t, 2, 4, fin); p.Set(0, 3 + t, fin); p.Set(0, 8 + t, fin);           // tail
                p.Rect(7, 9, 4, 2, fin);                                                          // back fin
                p.Disc(13f, 7.4f, 1.4f, C(250, 230, 120)); p.Set(13, 7, C(20, 16, 20));          // eye
                int jaw = f == 2 ? 2 : 0;
                p.Rect(12, 2 - jaw, 5, 2, red);
                for (int x = 12; x < 17; x += 2) { p.Set(x, 4 - jaw / 2, tooth); p.Set(x + 1, 3 - jaw, tooth); }
                p.Outline(ol);
                Save(p, $"Sprites/Enemies/piranha_{f}", new Vector2(0.5f, 1f / 12f));
            }

            // jellyfish: a glowing bell and trailing threads. 0 / 1 the bell pulses
            for (int f = 0; f < 2; f++)
            {
                var p = new Px(16, 20);
                Color32 bell = C(170, 120, 230, 220), bellL = C(230, 200, 255, 230), thread = C(200, 170, 255, 170), core = C(250, 240, 255);
                float w = f == 0 ? 6.4f : 5.4f, h = f == 0 ? 4.2f : 5f;
                p.Ellipse(8f, 14f, w, h, bell);
                p.Rect(2, 10, 12, 2, Clear);
                p.Ellipse(8f, 15f, w - 2f, h - 2f, bellL);
                p.Disc(8f, 14.5f, 1.4f, core);
                for (int i = 0; i < 4; i++)
                {
                    int x = 4 + i * 3 - (f == 1 ? 1 : 0) * (i % 2 == 0 ? 1 : -1);
                    for (int y = 1; y < 11; y++) if ((y + i) % 3 != 0) p.Set(x + ((y / 3 + i) % 2), y, thread);
                }
                p.Outline(C(70, 40, 110, 200));
                Save(p, $"Sprites/Enemies/jelly_{f}", new Vector2(0.5f, 1f / 20f));
            }

            // crab: a broad red shell on six legs. 0 / 1 walk, 2 claws raised
            for (int f = 0; f < 3; f++)
            {
                var p = new Px(22, 16);
                Color32 shell = C(200, 70, 54), shellD = C(140, 40, 36), shellL = C(244, 136, 104), leg = C(150, 50, 44), eye = C(20, 16, 20);
                int s = f == 1 ? 1 : 0;
                for (int i = 0; i < 3; i++) { p.Line(6 + i * 2, 4, 3 + i * 2 - s, 0, leg); p.Line(15 - i * 2, 4, 18 - i * 2 + s, 0, leg); }
                p.Ellipse(11f, 6.5f, 8f, 3.8f, shell); p.Ellipse(11f, 5.2f, 7.6f, 2f, shellD);
                p.Rect(7, 8, 8, 1, shellL); p.Set(9, 9, shellL);
                p.Rect(8, 10, 1, 2, shellD); p.Rect(13, 10, 1, 2, shellD); p.Set(8, 12, eye); p.Set(13, 12, eye);       // eyes on stalks
                if (f == 2)
                {
                    p.Disc(3f, 12f, 2.4f, shell); p.Disc(19f, 12f, 2.4f, shell); p.Rect(2, 12, 3, 1, shellD); p.Rect(18, 12, 3, 1, shellD);
                    p.Line(5, 8, 3, 10, leg); p.Line(17, 8, 19, 10, leg);
                }
                else { p.Disc(2.5f, 6f, 2.2f, shell); p.Disc(19.5f, 6f, 2.2f, shell); p.Rect(1, 6, 3, 1, shellD); p.Rect(18, 6, 3, 1, shellD); }
                p.Outline(C(60, 16, 18));
                Save(p, $"Sprites/Enemies/crab_{f}", new Vector2(0.5f, 1f / 16f));
            }

            // the whirlpool: a funnel of water turning (four turns of a quarter)
            for (int f = 0; f < 4; f++)
            {
                var p = new Px(40, 32);
                Color32 w0 = C(160, 220, 240, 150), w1 = C(220, 245, 255, 200), w2 = C(110, 180, 210, 120);
                float a0 = f * Mathf.PI * 0.5f / 4f;
                for (int arm = 0; arm < 3; arm++)
                    for (float t = 0f; t < 1f; t += 0.01f)
                    {
                        float ang = a0 + arm * Mathf.PI * 2f / 3f + t * 5.5f;
                        float rx = 3f + t * 16f, ry = 2f + t * 4f;
                        float y = 4f + t * 26f;
                        int x = Mathf.RoundToInt(20f + Mathf.Cos(ang) * rx), yy = Mathf.RoundToInt(y + Mathf.Sin(ang) * ry * 0.5f);
                        p.Set(x, yy, t > 0.6f ? w1 : t > 0.3f ? w0 : w2);
                        if (t > 0.5f) p.Set(x + 1, yy, w0);
                    }
                Save(p, $"Sprites/Traps/whirlpool_{f}", new Vector2(0.5f, 0f));
            }

            // glowing coral: the grotto's lamps (no torches under the sea). Three shapes: a branching fan, a cluster of
            // tubes, a round brain coral - each with tips that shine
            {
                Color32 cor = C(214, 96, 140), corD = C(150, 56, 100), tipC = C(150, 255, 230), tipL = C(230, 255, 250), rockC = C(46, 62, 70);
                for (int f = 0; f < 3; f++)
                {
                    var p = new Px(16, 14);
                    p.Rect(3, 0, 10, 2, rockC);
                    if (f == 0)
                    {
                        p.Line(8, 1, 8, 7, cor); p.Line(8, 5, 4, 10, cor); p.Line(8, 5, 12, 10, cor); p.Line(8, 7, 7, 12, cor); p.Line(5, 8, 2, 9, corD); p.Line(11, 8, 14, 9, corD);
                        foreach (var (x, y) in new[] { (4, 11), (12, 11), (7, 13), (2, 10), (14, 10) }) { p.Set(x, y, tipC); }
                        p.Set(7, 13, tipL);
                    }
                    else if (f == 1)
                    {
                        int[] hx = { 4, 7, 10, 12 }, hh = { 7, 11, 9, 6 };
                        for (int i = 0; i < 4; i++) { p.Rect(hx[i], 1, 2, hh[i], i % 2 == 0 ? cor : corD); p.Rect(hx[i], hh[i] + 1, 2, 1, tipC); p.Set(hx[i], hh[i] + 1, tipL); }
                    }
                    else
                    {
                        p.Ellipse(8f, 5f, 6f, 4.4f, cor); p.Ellipse(8f, 4f, 5.4f, 2.4f, corD);
                        for (int x = 4; x < 13; x += 2) p.Set(x, 7 + (x % 4 == 0 ? 1 : 0), tipC);
                        p.Set(8, 9, tipL);
                    }
                    p.Outline(C(30, 20, 34));
                    Save(p, $"Sprites/Props/glowcoral_{f}", new Vector2(0.5f, 0f));
                }
            }

            // the breath shown over a swimmer: a bubble, and a burst one
            {
                var p = new Px(6, 6);
                p.Disc(2.5f, 2.5f, 2.6f, C(150, 210, 240, 210)); p.Disc(2.5f, 2.5f, 1.6f, C(210, 240, 255, 160));
                p.Set(1, 4, C(255, 255, 255)); p.Set(2, 4, C(255, 255, 255));
                Save(p, "Sprites/Props/bubble", PCenter);
                var q = new Px(6, 6);
                foreach (var (x, y) in new[] { (0, 2), (1, 0), (4, 0), (5, 3), (2, 5), (4, 5) }) q.Set(x, y, C(150, 210, 240, 150));
                Save(q, "Sprites/Props/bubble_empty", PCenter);
            }

            // the Deepjaw: a great anglerfish (0 jaws shut, 1 gaping, 2 its lantern charged). A round dark body, a huge underbite full of needle teeth, a
            // little eye, ragged fins, and a lantern on a stalk over its brow.
            Color32 skin = C(52, 58, 74), skinD = C(32, 36, 50), skinL = C(92, 100, 120), belly = C(118, 112, 120), finC = C(70, 76, 96),
                    mouth = C(70, 16, 30), toothC = C(240, 236, 214), eyeC = C(210, 240, 200), lamp = C(236, 250, 150), lampCore = C(255, 255, 230), stalk = C(104, 112, 130);
            for (int f = 0; f < 3; f++)
            {
                var p = new Px(60, 48);
                int gape = f == 1 ? 8 : 2;
                // tail fin and back fins
                for (int y = 8; y < 30; y++) { int w = 7 - Mathf.Abs(y - 19) / 2; if (w > 0) p.Rect(1, y, w, 1, y % 3 == 0 ? skinL : finC); }
                p.Rect(6, 16, 4, 6, skin);
                for (int x = 16; x < 30; x += 4) p.Rect(x, 35, 3, 3 - (x / 4) % 2, finC);
                // the body: round, heavy, darker on the back
                p.Ellipse(27f, 20f, 19f, 15f, skin);
                p.Ellipse(26f, 27f, 16f, 7f, skinD);
                p.Ellipse(28f, 11f, 15f, 6f, belly);
                foreach (var (sx, sy) in new[] { (16, 26), (22, 30), (30, 28), (19, 18), (26, 22) }) p.Set(sx, sy, skinL);
                // the jaws: the lower one juts out past the upper; the mouth opens between them
                int mid = 17;
                p.Ellipse(41f, mid + 6f, 13f, 7f, skin);                                                // upper jaw
                p.Ellipse(43f, mid - 4f - gape * 0.5f, 15f, 7f, belly);                               // lower jaw
                p.Rect(30, mid - gape / 2, 26, gape, mouth);
                for (int x = 31; x < 56; x += 3)
                {
                    p.Rect(x, mid + gape - gape / 2 - 1, 1, 3, toothC);                                  // teeth down from the upper jaw
                    p.Rect(x + 1, mid - gape / 2 - 1, 1, 4, toothC);                                     // and up from the lower
                }
                // a pectoral fin
                p.Line(20, 15, 14, 9, finC); p.Line(21, 14, 15, 7, finC); p.Line(22, 13, 18, 7, finC);
                p.Outline(ol);
                // the eye (after the outline: it shines a little)
                p.Disc(40f, 27f, 2.2f, eyeC); p.Set(40, 27, C(20, 20, 30)); p.Set(41, 28, C(255, 255, 255));
                // the lantern on its stalk, over the brow and out in front
                foreach (int o in new[] { 0, 1 })
                {
                    p.Line(33 + o, 33, 37 + o, 41, stalk); p.Line(37, 41 + o, 44, 44 + o, stalk); p.Line(44, 44 - o, 49, 42 - o, stalk);
                }
                Color32 lit = f == 2 ? C(200, 250, 255) : lamp;
                p.Disc(51f, 40f, f == 2 ? 3.6f : 3.1f, C(60, 64, 40)); p.Disc(51f, 40f, f == 2 ? 3f : 2.5f, lit); p.Disc(51f, 40.5f, 1.2f, lampCore);
                if (f == 2) for (int k = 0; k < 6; k++) p.Set(10 + k * 7, 20 + (k % 2) * 6, C(170, 245, 255));
                Save(p, $"Sprites/Bosses/deepjaw_{f}", new Vector2(0.5f, 5f / 48f));      // (its pivot at the bottom of its belly: it lies on the ground)
            }
            // its spout: a gout of water
            {
                var p = new Px(10, 10);
                p.Disc(5f, 5f, 3.6f, C(120, 200, 240, 220)); p.Disc(4.4f, 5.6f, 2.2f, C(200, 240, 255, 230)); p.Set(3, 7, C(255, 255, 255));
                Save(p, "Sprites/Bosses/watershot", PCenter);
            }

            // Flippers: a pair of webbed fins
            {
                var p = ItemCanvas();
                Color32 rub = C(52, 140, 150), rubD = C(30, 92, 104), rubL = C(120, 210, 210), strap = C(70, 60, 50);
                p.Rect(2, 1, 6, 9, rub); p.Rect(2, 1, 6, 2, rubD); p.Rect(3, 10, 4, 2, strap);
                p.Rect(9, 3, 6, 9, rub); p.Rect(9, 3, 6, 2, rubD); p.Rect(10, 12, 4, 2, strap);
                for (int y = 3; y < 9; y += 2) { p.Set(4, y, rubL); p.Set(11, y + 2, rubL); }
                p.Outline(ol);
                Save(p, "Sprites/Items/flippers", PItem);
            }
            // Diving Helm: a round brass helm with a glass port
            {
                var p = ItemCanvas();
                Color32 brass = C(206, 158, 72), brassD = C(140, 100, 40), brassL = C(250, 214, 130), glass = C(120, 200, 230), glassL = C(220, 245, 255);
                p.Disc(8f, 8f, 6.6f, brass); p.Rect(3, 1, 11, 2, brassD);
                p.Disc(8f, 8.5f, 3.4f, brassD); p.Disc(8f, 8.5f, 2.6f, glass); p.Set(7, 10, glassL); p.Set(6, 9, glassL);
                p.Set(3, 12, brassL); p.Set(4, 13, brassL);
                p.Rect(13, 6, 2, 3, brassD);
                p.Outline(ol);
                Save(p, "Sprites/Items/divinghelm", PItem);
            }
        }

        /// <summary>The Deepjaw's achievement: an eel's head rising from a wave (24 px, inside the achievement frame).</summary>
        static void GrottoAchievementArt()
        {
            var v = new Px(24, 24);
            v.Rect(0, 0, 24, 24, C(10, 22, 40));
            v.Ellipse(10f, 9f, 9f, 7f, C(60, 66, 84));
            v.Ellipse(15f, 5f, 8f, 3f, C(120, 114, 120));
            v.Rect(9, 7, 13, 2, C(80, 20, 34));
            for (int x = 10; x < 22; x += 2) { v.Set(x, 8, C(240, 236, 214)); v.Set(x + 1, 7, C(240, 236, 214)); }
            v.Set(13, 12, C(210, 240, 200));
            v.Line(7, 14, 10, 19, C(90, 98, 114)); v.Line(10, 19, 16, 20, C(90, 98, 114));
            v.Disc(18f, 19f, 2.6f, C(210, 255, 200)); v.Set(18, 19, C(255, 255, 235));
            Save(v, "UI/ach_" + "boss_deepjaw", PCenter);
        }
    }
}
