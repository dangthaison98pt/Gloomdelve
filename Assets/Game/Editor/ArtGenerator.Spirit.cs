using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// Glim, the snow spirit that walks a new climber through the tutorial (TutorialSpirit): a round puff of
    /// glowing snow with two dark eyes, a curl of frost on its head and a wisp of a tail. Frames: 0-3 it floats
    /// (the tail sways, the body breathes), 4 a blink, 5 talking (mouth open). First versions only: every file is
    /// the user's from then on.
    /// </summary>
    public static partial class ArtGenerator
    {
        static void SpiritArt()
        {
            const int S = 20;
            Color32 rim = C(70, 110, 170), outer = C(150, 200, 245), mid = C(206, 232, 255), core = C(250, 253, 255),
                    eye = C(28, 34, 66), shine = C(255, 255, 255), blush = C(255, 176, 196), frost = C(180, 236, 255), mouth = C(60, 40, 80);
            for (int f = 0; f < 6; f++)
            {
                var p = new Px(S, S);
                int a = f < 4 ? f : 0;
                float breathe = a == 1 || a == 2 ? 0.25f : 0f;
                // the tail: a wisp that sways from side to side under the body
                int[] sway = { 0, 1, 0, -1 };
                int sw = sway[a];
                p.Disc(10f + sw * 0.5f, 5.5f, 2.2f, outer);
                p.Disc(10f + sw, 3.5f, 1.5f, outer);
                p.Set(10 + sw * 2, 2, outer);
                p.Set(10 + sw * 2 + (sw >= 0 ? 1 : -1), 1, mid);
                // the body: a round puff, lighter towards its middle and top
                p.Disc(10f, 9.5f, 6.2f + breathe, outer);
                p.Disc(9.6f, 10f, 5f + breathe, mid);
                p.Disc(9.2f, 10.6f, 3.4f, core);
                // little puffs at the sides, like arms of snow
                p.Disc(3.6f, 8f + (a == 1 ? 0.6f : a == 3 ? -0.4f : 0f), 1.5f, outer);
                p.Disc(16.4f, 8f + (a == 3 ? 0.6f : a == 1 ? -0.4f : 0f), 1.5f, outer);
                // the curl of frost on its head
                p.Set(10, 16, frost); p.Set(11, 17, frost); p.Set(12, 17, frost); p.Set(12, 18, shine); p.Set(9, 16, mid);
                p.Set(8, 17, frost);
                // eyes (a line when it blinks), a shine in each, rosy cheeks
                if (f == 4)
                {
                    p.Set(7, 10, eye); p.Set(8, 10, eye); p.Set(12, 10, eye); p.Set(13, 10, eye);
                }
                else
                {
                    p.Rect(7, 9, 2, 3, eye); p.Rect(12, 9, 2, 3, eye);
                    p.Set(7, 11, shine); p.Set(12, 11, shine);
                }
                p.Set(6, 8, blush); p.Set(14, 8, blush);
                if (f == 5) { p.Rect(9, 6, 3, 2, mouth); p.Set(10, 7, blush); }
                else p.Set(10, 7, mouth);
                p.Outline(rim);
                Save(p, "Sprites/Props/spirit_" + f, PCenter);
            }
        }
    }
}
