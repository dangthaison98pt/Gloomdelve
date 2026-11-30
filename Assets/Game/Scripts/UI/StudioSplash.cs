using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Gloomdelve
{
    /// <summary>
    /// The studio's logo when the game opens: a beat of black, then the logo builds itself (the mountain's steps
    /// drop into place from the bottom up, the snow settles on the peak, the Sunstone falls onto it with a bounce and
    /// a glint, the O lights up, the name rises letter by letter, "STUDIO" fades in, a gleam sweeps across the
    /// mountain), holds a moment, then grows a little as the whole screen fades to the menu. Any key, button or click
    /// skips to the fade.
    /// The picture is the file Art/UI/studio_logo.png, read as it is: what each pixel does in the animation is told
    /// by its colour and place (red rock by its 4-pixel row, pale snow, white O, gold Sunstone, lone pixels twinkle,
    /// the lines of letters below the mountain), so an edited logo still animates.
    /// Once per launch, on the main menu.
    /// </summary>
    public class StudioSplash : MonoBehaviour
    {
        /// <summary>The splash was played (or skipped) this launch: back to the menu later, no splash.</summary>
        public static bool Shown;
        /// <summary>The splash is on the screen (the menu waits under it).</summary>
        public static bool Running;

        const float Delay = 0.45f, Speed = 0.85f, Hold = 0.8f, Out = 0.7f, ZoomOut = 0.12f;
        const float AnimEnd = 3.05f;
        static readonly Color32 Bg = new Color32(6, 6, 12, 255);

        enum Kind { Rock, Snow, Ring, Gem, Spark, Word, Studio }
        struct Px { public int x, y; public Color32 c; public Kind k; public int group; public Color32 under; }

        readonly List<Px> pixels = new List<Px>();
        int W, H, steps, mountainTop, mountainBottom, words;
        RectInt ring;
        Color32[] frame;
        Texture2D tex;
        RawImage view;
        CanvasGroup group;
        string shotDir;
        float[] shotTimes;

        /// <summary>Plays the splash over the screen. <paramref name="shotDir"/>: (tests) not skippable, and a picture of
        /// the screen is saved there at a few moments of the animation (splash_1.png ...).</summary>
        public static StudioSplash Play(Sprite logo, string shotDir = null)
        {
            Shown = true;
            if (logo == null) return null;
            var go = new GameObject("Studio Splash");
            var s = go.AddComponent<StudioSplash>();
            s.shotDir = shotDir;
            if (!s.Build(logo)) { Destroy(go); return null; }
            Running = true;
            s.StartCoroutine(s.Run());
            return s;
        }

        // ------------------------------------------------------------------ reading the logo

        bool Build(Sprite logo)
        {
            var src = Read(logo);
            if (src == null) return false;
            var r = logo.rect;
            W = (int)r.width; H = (int)r.height;
            // top-down copy (row 0 = top), so the rows read like the drawing
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++) px[y * W + x] = src[(H - 1 - y) * W + x];
            bool Solid(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && px[y * W + x].a > 40;
            bool Alone(int x, int y)
            {
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if ((dx != 0 || dy != 0) && Solid(x + dx, y + dy)) return false;
                return true;
            }
            static bool Red(Color32 c) => c.r > 90 && c.r > c.g + 40 && c.g < 120;
            static bool Gold(Color32 c) => c.r > 200 && c.g > 110 && c.b < 150;
            static bool White(Color32 c) => c.r > 250 && c.g > 250 && c.b > 250;

            // the mountain: from the first row with red rock to the last; below it, the lines of letters
            // (the mountain ends at the first row with nothing in it: the name under it is red too)
            mountainTop = -1; mountainBottom = -1;
            for (int y = 0; y < H && mountainTop < 0; y++)
                for (int x = 0; x < W; x++)
                    if (Solid(x, y) && Red(px[y * W + x]) && !Alone(x, y)) { mountainTop = y; break; }
            // (and starts higher, at the top of the snow on it: rows above the first red one that join it)
            while (mountainTop > 0)
            {
                bool any = false;
                for (int x = 0; x < W && !any; x++) any = Solid(x, mountainTop - 1) && !Alone(x, mountainTop - 1) && !Gold(px[(mountainTop - 1) * W + x]);
                if (!any) break;
                mountainTop--;
            }
            if (mountainTop < 0) { mountainTop = 0; mountainBottom = H / 2; }
            else
                for (mountainBottom = mountainTop; mountainBottom + 1 < H; mountainBottom++)
                {
                    bool any = false;
                    for (int x = 0; x < W && !any; x++) any = Solid(x, mountainBottom + 1) && !Alone(x, mountainBottom + 1);
                    if (!any) break;
                }
            // the rock colours either side of the ridge (what the snow and the O cover before they come)
            var lit = new Dictionary<int, int>(); var dark = new Dictionary<int, int>();
            int ridge = W / 2;
            for (int y = mountainTop; y <= mountainBottom; y++)
                for (int x = 0; x < W; x++)
                {
                    var c = px[y * W + x];
                    if (c.a < 200 || !Red(c)) continue;
                    var d = x < ridge ? lit : dark; int key = c.r << 16 | c.g << 8 | c.b;
                    d[key] = d.TryGetValue(key, out int n) ? n + 1 : 1;
                }
            Color32 Most(Dictionary<int, int> d, Color32 fb)
            {
                int best = -1, k = 0; foreach (var kv in d) if (kv.Value > best) { best = kv.Value; k = kv.Key; }
                return best < 0 ? fb : new Color32((byte)(k >> 16), (byte)(k >> 8), (byte)k, 255);
            }
            Color32 litC = Most(lit, new Color32(226, 86, 68, 255)), darkC = Most(dark, new Color32(152, 36, 30, 255));
            steps = (mountainBottom - mountainTop) / 4 + 1;

            // the lines of letters under the mountain: rows with ink, split where a blank row parts them
            var lines = new List<Vector2Int>();
            for (int y = mountainBottom + 1, start = -1; y <= H; y++)
            {
                bool ink = false;
                if (y < H) for (int x = 0; x < W && !ink; x++) ink = Solid(x, y) && !Alone(x, y);
                if (ink && start < 0) start = y;
                if (!ink && start >= 0) { lines.Add(new Vector2Int(start, y - 1)); start = -1; }
            }
            // each letter of a line: a run of columns with ink, parted by blank columns
            int LetterOf(Vector2Int line, int x)
            {
                int n = 0; bool inLetter = false;
                for (int cx = 0; cx <= x; cx++)
                {
                    bool ink = false;
                    for (int y = line.x; y <= line.y && !ink; y++) ink = Solid(cx, y);
                    if (ink && !inLetter) n++;
                    inLetter = ink;
                }
                return n - 1;
            }

            int rx0 = W, ry0 = H, rx1 = -1, ry1 = -1;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (!Solid(x, y)) continue;
                    var c = px[y * W + x];
                    var p = new Px { x = x, y = y, c = c, under = x < ridge ? litC : darkC };
                    int li = -1;
                    for (int i = 0; i < lines.Count; i++) if (y >= lines[i].x && y <= lines[i].y) li = i;
                    if (li >= 0) { p.k = li == 0 ? Kind.Word : Kind.Studio; p.group = LetterOf(lines[li], x); if (li == 0) words = Mathf.Max(words, p.group + 1); }
                    else if (Alone(x, y)) p.k = Kind.Spark;
                    else if (Gold(c)) p.k = Kind.Gem;
                    else if (y < mountainTop) p.k = Kind.Spark;
                    else if (White(c)) { p.k = Kind.Ring; rx0 = Mathf.Min(rx0, x); ry0 = Mathf.Min(ry0, y); rx1 = Mathf.Max(rx1, x); ry1 = Mathf.Max(ry1, y); }
                    else if (Red(c)) p.k = Kind.Rock;
                    else p.k = Kind.Snow;
                    p.group = p.k == Kind.Rock || p.k == Kind.Snow || p.k == Kind.Ring ? (Mathf.Min(y, mountainBottom) - mountainTop) / 4 : p.group;
                    if (p.k == Kind.Spark) p.group = (x * 7 + y * 13) % 5;
                    pixels.Add(p);
                }
            ring = rx1 >= 0 ? new RectInt(rx0, ry0, rx1 - rx0 + 1, ry1 - ry0 + 1) : new RectInt(ridge - 4, (mountainTop + mountainBottom) / 2, 8, 8);
            frame = new Color32[W * H];
            tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "StudioLogo" };

            // the screen: black over everything, the logo in the middle, as large as whole pixels allow
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasGroup));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            group = canvasGo.GetComponent<CanvasGroup>();
            group.blocksRaycasts = true;
            var bg = new GameObject("Bg", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            bg.transform.SetParent(canvasGo.transform, false);
            bg.color = Bg;
            var brt = bg.rectTransform; brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = brt.offsetMax = Vector2.zero;
            view = new GameObject("Logo", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            view.transform.SetParent(canvasGo.transform, false);
            view.texture = tex;
            view.raycastTarget = false;
            return true;
        }

        /// <summary>The sprite's pixels, whatever its import settings (copied through the graphics card when the
        /// texture is not readable). Bottom-up, as Unity keeps them.</summary>
        static Color32[] Read(Sprite s)
        {
            var t = s.texture; var r = s.rect;
            int w = (int)r.width, h = (int)r.height;
            if (t.isReadable)
            {
                var all = t.GetPixels32();
                var o = new Color32[w * h];
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) o[y * w + x] = all[((int)r.y + y) * t.width + (int)r.x + x];
                return o;
            }
            var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            Graphics.Blit(t, rt);
            RenderTexture.active = rt;
            var cpu = new Texture2D(w, h, TextureFormat.RGBA32, false);
            cpu.ReadPixels(new Rect(r.x, r.y, w, h), 0, 0, false);
            cpu.Apply(false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = cpu.GetPixels32();
            Destroy(cpu);
            return px;
        }

        // ------------------------------------------------------------------ one moment of the animation

        static float EaseOut(float p) { p = Mathf.Clamp01(p); float q = 1f - p; return 1f - q * q * q; }
        static float EaseOutBack(float p) { p = Mathf.Clamp01(p) - 1f; const float k = 1.9f; return 1f + (k + 1f) * p * p * p + k * p * p; }

        void Set(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            frame[(H - 1 - y) * W + x] = c;
        }

        void Draw(float t)
        {
            var clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < frame.Length; i++) frame[i] = clear;
            const float RockT = 0.08f, RockStep = 0.05f, RockDur = 0.16f, SnowT = 0.95f, GemT = 1.1f, GemDur = 0.34f, RingT = 1.4f,
                        WordT = 1.6f, WordStep = 0.07f, StudioT = 2.25f, ShineT = 2.5f, ShineDur = 0.45f;
            // the gem lands, then its sparks and the snowflakes come one by one
            float sparkT = GemT + GemDur - 0.05f;
            foreach (var p in pixels)
            {
                int dy = 0; var c = p.c;
                switch (p.k)
                {
                    case Kind.Rock: case Kind.Snow: case Kind.Ring:
                    {
                        float t0 = RockT + (steps - 1 - p.group) * RockStep;      // the bottom step first
                        if (t < t0) continue;
                        dy = -Mathf.RoundToInt(10f * (1f - EaseOut((t - t0) / RockDur)));
                        if (p.k == Kind.Snow && t < SnowT) c = p.under;
                        else if (p.k == Kind.Snow && t < SnowT + 0.18f) dy = -Mathf.RoundToInt(6f * (1f - EaseOut((t - SnowT) / 0.18f)));
                        if (p.k == Kind.Ring && t < RingT + 0.12f) c = p.under;
                        break;
                    }
                    case Kind.Gem:
                        if (t < GemT) continue;
                        dy = -Mathf.RoundToInt(22f * (1f - EaseOutBack((t - GemT) / GemDur)));
                        break;
                    case Kind.Spark:
                    {
                        float t0 = sparkT + p.group * 0.12f;
                        if (t < t0) continue;
                        float a = EaseOut((t - t0) / 0.25f);
                        c.a = (byte)(c.a * a);
                        break;
                    }
                    case Kind.Word:
                    {
                        float q = (t - (WordT + p.group * WordStep)) / 0.22f;
                        if (q < 0f) continue;
                        dy = Mathf.RoundToInt(4f * (1f - EaseOut(q)));            // rises from below
                        c.a = (byte)(c.a * EaseOut(q));
                        break;
                    }
                    case Kind.Studio:
                    {
                        float q = (t - StudioT) / 0.4f;
                        if (q < 0f) continue;
                        c.a = (byte)(c.a * EaseOut(q));
                        break;
                    }
                }
                Set(p.x, p.y + dy, c);
            }
            // the O: a point of light, a block, then the ring
            if (t >= RingT && t < RingT + 0.12f)
            {
                var w = new Color32(255, 255, 255, 255);
                int cx = ring.x + ring.width / 2, cy = ring.y + ring.height / 2;
                int half = t < RingT + 0.06f ? 1 : Mathf.Max(ring.width, ring.height) / 2;
                for (int y = cy - half; y < cy + half; y++) for (int x = cx - half; x < cx + half; x++) Set(x, y, w);
            }
            // the gleam across the mountain (only over what is drawn)
            if (t >= ShineT && t < ShineT + ShineDur)
            {
                float b = Mathf.Lerp(-20f, W + 50f, (t - ShineT) / ShineDur);
                for (int y = 0; y <= mountainBottom; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float d = Mathf.Abs(x + y * 0.5f - b);
                        if (d > 4f) continue;
                        int i = (H - 1 - y) * W + x;
                        var c = frame[i];
                        if (c.a == 0) continue;
                        var lc = Color32.Lerp(c, new Color32(255, 255, 255, c.a), d < 2f ? 0.5f : 0.25f);
                        frame[i] = lc;
                    }
            }
            tex.SetPixels32(frame);
            tex.Apply(false);
        }

        // ------------------------------------------------------------------ the run of it

        static bool AnyPress()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
            if (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame)) return true;
            foreach (var pad in Gamepad.all)
                foreach (var c in pad.allControls)
                    if (c is UnityEngine.InputSystem.Controls.ButtonControl b && !b.synthetic && b.wasPressedThisFrame) return true;
            return false;
        }

        void Fit()
        {
            // whole-pixel zoom: the logo about half the height of the screen
            int zoom = Mathf.Max(1, Mathf.FloorToInt(Screen.height * 0.6f / H));
            view.rectTransform.sizeDelta = new Vector2(W * zoom, H * zoom);
            view.rectTransform.anchoredPosition = Vector2.zero;
        }

        IEnumerator Run()
        {
            bool test = shotDir != null;
            shotTimes = test ? new[] { 0.45f, 1.0f, 1.35f, 1.9f, 2.65f, AnimEnd } : null;
            int shot = 0;
            // the first frames after launch can take long: never let the animation jump more than 1/30 s a frame
            float Step() => Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            // the menu under it takes no keys until it is gone (the key that skips must not also press Start)
            var es = UnityEngine.EventSystems.EventSystem.current;
            var selected = es != null ? es.currentSelectedGameObject : null;
            if (es != null) es.enabled = false;
            Fit();
            Draw(0f);
            bool skip = false;
            for (float w = 0f; w < Delay && !(skip = !test && AnyPress()); w += Step()) yield return null;
            float t = 0f;
            for (; !skip && t < AnimEnd + Hold && !(skip = !test && AnyPress()); t += test ? 1f / 30f : Step() * Speed)
            {
                Fit();
                Draw(t);
                if (test && shot < shotTimes.Length && t >= shotTimes[shot])
                {
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(shotDir, $"splash_{++shot}.png"));
                    yield return new WaitForSecondsRealtime(0.15f);
                }
                yield return null;
            }
            Draw(99f);                                            // skipped part way: the whole logo, then the fade
            for (t = 0f; t < Out; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.SmoothStep(0f, 1f, t / Out);
                group.alpha = 1f - p;
                view.rectTransform.localScale = Vector3.one * (1f + ZoomOut * p);
                yield return null;
            }
            if (es != null) { es.enabled = true; if (selected != null) es.SetSelectedGameObject(selected); }
            Running = false;
            Destroy(tex);
            Destroy(gameObject);
        }

        void OnDestroy() { if (Running) Running = false; }
    }
}
