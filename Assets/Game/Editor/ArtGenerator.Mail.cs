using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    public static partial class ArtGenerator
    {
        static Px FromRows(string[] rows, System.Collections.Generic.Dictionary<char, Color32> pal)
        {
            var o = new Px(rows[0].Length, rows.Length);
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (pal.TryGetValue(rows[y][x], out var col)) o.Set(x, rows.Length - 1 - y, col);
            return o;
        }

        /// <summary>
        /// The Midnight Guest's mail (a key item): a short shirt of dark rings with an ember glow in their seams, a
        /// collar of black leather and a belt with a red stone - its picture in the bag and in his shop. Made only if
        /// the file is not there.
        /// </summary>
        static void MailArt(string d)
        {
            string[] rows =
            {
                "....bbbbbb....",
                "..bbcbbbbcbb..",
                ".mmmcbbbbcmmm.",
                "mmlmlmmmmlmlmm",
                "mlmrmlmlmrmlml",
                "mmlmlmmmmlmlmm",
                "mm.mlmrmlmm.mm",
                "...lmlmlmlm...",
                "...mlmrmlml...",
                "...ttttottt...",
                "...mlmlmlml...",
                "...lmlmrmlm...",
                "...mmmmmmmm...",
            };
            var pal = new System.Collections.Generic.Dictionary<char, Color32>
            {
                { 'b', C(46, 34, 40) }, { 'c', C(78, 56, 62) },             // the black leather collar
                { 'm', C(82, 84, 100) }, { 'l', C(150, 154, 172) },         // the rings, dark and catching the light
                { 'r', C(230, 90, 50) },                                    // an ember glow in the seams
                { 't', C(40, 28, 30) }, { 'o', C(220, 50, 60) },            // the belt and its red stone
            };
            var q = Padded(FromRows(rows, pal), 2);
            q.Outline(C(20, 14, 20));
            SaveWithRing(q, d + "mail", new Vector2(0.5f, 2f / q.h));
        }

        /// <summary>
        /// A singing crystal of the Geode (SongCrystal): a tall pale crystal with two small ones at its foot, nearly
        /// white so the game can tint it (resting blue, green for a right note, red for a wrong one). Made only if the
        /// file is not there.
        /// </summary>
        static void SongCrystalArt()
        {
            string[] rows =
            {
                ".....w.....",
                "....wlw....",
                "....wlm....",
                "...wllmm...",
                "...wlllm...",
                "...wllmm...",
                "...wlllm...",
                "...wllmm...",
                "...wlllm...",
                "...wllmm...",
                "...wlllm...",
                ".w.wllmm.w.",
                "wlmwlllmwlm",
                "wlmwllmmwlm",
                "wllmllmmllm",
                ".mmmmmmmmm.",
            };
            var pal = new System.Collections.Generic.Dictionary<char, Color32>
            {
                { 'w', C(255, 255, 255) }, { 'l', C(226, 236, 248) }, { 'm', C(170, 186, 214) },
            };
            var q = Padded(FromRows(rows, pal), 1);
            q.Outline(C(60, 70, 100));
            Save(q, "Sprites/Props/song_crystal", new Vector2(0.5f, 1f / q.h));
        }

        /// <summary>
        /// The Midnight Guest (Demon): a tall figure in a black hooded coat, two curled horns through the hood, a pale
        /// grey face in its shadow with red eyes, long fingers, the hem of the coat smouldering. Made only if the file
        /// is not there.
        /// </summary>
        static void DemonArt()
        {
            string[] rows =
            {
                "..h..........h..",
                ".hh..........hh.",
                ".hH..kkkkkk..Hh.",
                "..hHkkkkkkkkHh..",
                "...kkkkkkkkkk...",
                "...kkffffffkk...",
                "...kkfeffefkk...",
                "...kkffffffkk...",
                "...kkkfmmfkkk...",
                "..kkkkkkkkkkkk..",
                ".kkkKkkkkkkKkkk.",
                ".kkkKkkrrkkKkkk.",
                "kkk.Kkkrrkk.Kkkk",
                "kk..Kkkkkkk..Kkk",
                "gg..Kkkkkkk..Kgg",
                "....Kkkkkkkk.K..",
                "....kkkkkkkkk...",
                "....kkkkkkkkk...",
                "...kkkkkkkkkkk..",
                "...kkkkkkkkkkk..",
                "...kkkkkkkkkkk..",
                "..kkkkkkkkkkkkk.",
                "..kkkkkkkkkkkkk.",
                "..kkkkkkkkkkkkk.",
                "..eakeakkeakeak.",
                "...a..a..a..a...",
            };
            var pal = new System.Collections.Generic.Dictionary<char, Color32>
            {
                { 'h', C(120, 96, 84) }, { 'H', C(170, 146, 128) },         // the horns
                { 'k', C(24, 20, 30) }, { 'K', C(44, 36, 54) },             // the coat and its folds
                { 'f', C(150, 146, 160) }, { 'm', C(70, 50, 60) },          // the face in the hood, the mouth
                { 'e', C(255, 60, 50) },                                    // the eyes; the smoulder at the hem
                { 'r', C(150, 30, 40) },                                    // the clasp at the chest
                { 'g', C(150, 146, 160) },                                  // the long fingers
                { 'a', C(255, 140, 60) },                                   // the embers falling from the hem
            };
            var q = Padded(FromRows(rows, pal), 1);
            q.Outline(C(10, 6, 12));
            Save(q, "Sprites/NPC/demon", new Vector2(0.5f, 1f / q.h));
        }
    }
}
