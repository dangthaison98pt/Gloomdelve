using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Drowned Grotto: draws the water of a level and moves its tides. One of these per level that has water
    /// (WaterPools). Each column of a pool is drawn as a sheet of water from its floor up to the surface (in front of
    /// whoever swims in it, so they show through it), with a lighter line where the surface is, rippling a little.
    /// The tide of every pool is moved here, by the level's own clock. While the bot replays the route check's
    /// path (an autotest), the water stays at its low tide - where the check measured it.
    /// </summary>
    public class WaterView : Entity
    {
        public Color waterColor = new Color(0.2f, 0.48f, 0.66f, 0.5f);
        public Color deepColor = new Color(0.1f, 0.26f, 0.42f, 0.62f);
        public Color surfaceColor = new Color(0.7f, 0.92f, 1f, 0.85f);
        [Tooltip("Sprite: a white unit square with its pivot at the bottom (GameConfig.unitSquareFoot).")] public Sprite square;

        /// <summary>The water stays at its low tide (an autotest replaying the route check's path).</summary>
        public static bool HoldTide;

        class Run { public int pool, x, y0, y1; public SpriteRenderer body, deep, top; }
        readonly List<Run> runs = new List<Run>();
        bool dirty = true;
        float clock;
        TileGrid grid;

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (sr != null) sr.enabled = false;
            grid = World.Grid;
            if (grid != null) grid.TileChanged += OnTileChanged;
            if (square == null && World.config != null) square = World.config.unitSquareFoot;
        }

        protected override void OnDespawn()
        {
            base.OnDespawn();
            if (grid != null) grid.TileChanged -= OnTileChanged;
        }

        void OnDestroy() { if (grid != null) grid.TileChanged -= OnTileChanged; }

        void OnTileChanged(int x, int y) { if (grid.PoolAt(x, y) >= 0) dirty = true; }

        public override void Tick(float dt)
        {
            var g = World.Grid;
            if (g == null) return;
            clock += dt;
            if (HoldTide) g.LowTide();
            else g.Tide(clock);
            // now and then a bubble rises from the bottom of a pool near the player
            var p = World.Player;
            if (p != null && World.Frame % 17 == 0 && g.PoolCount > 0)
            {
                int i = World.fxRandom.Next(g.PoolCount);
                var pool = g.GetPool(i);
                if (Mathf.Abs((pool.xMin + pool.xMax) * 0.5f - p.pos.x) < 14f && Mathf.Abs(pool.yMin - p.pos.y) < 9f)
                {
                    int x = pool.xMin + World.fxRandom.Next(pool.xMax - pool.xMin + 1);
                    if (g.IsWater(x, pool.yMin)) Fx.Bubbles(new Vector2(x + 0.5f, pool.yMin + 0.2f), 1);
                }
            }
        }

        SpriteRenderer Part(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = square;
            if (sr != null) r.sharedMaterial = sr.sharedMaterial;
            r.sortingOrder = order;
            return r;
        }

        void Rebuild()
        {
            dirty = false;
            foreach (var r in runs) { if (r.body != null) Destroy(r.body.gameObject); if (r.deep != null) Destroy(r.deep.gameObject); if (r.top != null) Destroy(r.top.gameObject); }
            runs.Clear();
            var g = World.Grid;
            if (g == null || square == null) return;
            for (int i = 0; i < g.PoolCount; i++)
            {
                var pool = g.GetPool(i);
                for (int x = pool.xMin; x <= pool.xMax; x++)
                {
                    int y = pool.yMin;
                    while (y <= pool.yMax)
                    {
                        if (g.PoolAt(x, y) != i || g.IsSolid(x, y)) { y++; continue; }
                        int y0 = y;
                        while (y <= pool.yMax && g.PoolAt(x, y) == i && !g.IsSolid(x, y)) y++;
                        runs.Add(new Run { pool = i, x = x, y0 = y0, y1 = y - 1, body = Part("Water", 30), deep = Part("Deep", 30), top = Part("Surface", 31) });
                    }
                }
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (dirty) Rebuild();
            var g = World != null ? World.Grid : null;
            if (g == null) return;
            float t = Time.time;
            foreach (var r in runs)
            {
                float level = g.GetPool(r.pool).level;
                float top = Mathf.Min(level, r.y1 + 1f);
                float h = top - r.y0;
                bool on = h > 0.01f;
                r.body.enabled = r.deep.enabled = on;
                // a surface wherever the water meets air: under its level, or at the top of a column that ends in a pocket of air
                bool surface = on && (level <= r.y1 + 1f || (!g.IsSolid(r.x, r.y1 + 1) && g.PoolAt(r.x, r.y1 + 1) != r.pool));
                r.top.enabled = surface;
                if (!on) continue;
                // (it reaches two pixels down over the rock it stands on: no seam of
                //  rock or doorway shows between the water and the ground; side by side the columns only meet, so the
                //  see-through water is not doubled where they touch)
                float lip = g.IsSolid(r.x, r.y0 - 1) ? 2f / 16f : 0f;
                r.body.transform.position = new Vector3(r.x + 0.5f, r.y0 - lip, 0f);
                r.body.transform.localScale = new Vector3(1f, h + lip, 1f);
                r.body.color = waterColor;
                // (one even sheet: a darker band for the deep part made every column of a pool a different shade
                //  wherever the columns start at different heights)
                r.deep.enabled = false;
                if (surface)
                {
                    float wave = Mathf.Sin(t * 2.2f + r.x * 0.9f) * 0.03f;
                    r.top.transform.position = new Vector3(r.x + 0.5f, top - 0.1f + wave, 0f);
                    r.top.transform.localScale = new Vector3(1f, 0.1f, 1f);
                    r.top.color = surfaceColor;
                }
            }
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
    }
}
