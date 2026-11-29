using System;

namespace Gloomdelve
{
    public enum TileType : byte
    {
        Empty = 0,
        Dirt = 1,        // destructible
        Bedrock = 2,     // indestructible, distinct visuals
        Platform = 3,    // one-way wooden platform
        Ladder = 4,      // climbable; top-most ladder cell acts as a one-way platform
        Spikes = 5,      // non-solid; kills when falling into it
        ArrowTrap = 6,   // solid destructible block with a trap entity
        GoldVein = 7,    // dirt with gold inside (drops gold when destroyed)
        GemVein = 8,     // dirt with a gem inside
        VentBlock = 9,   // solid destructible block with a flame vent entity
        Brick = 10,      // destructible stone brick (final vault)
        Rubble = 11,     // cracked rubble: blocks the way, cleared by bombs (bomb puzzle gates)
    }

    /// <summary>Pure data tile grid. (0,0) is bottom-left; y goes up. Out of bounds counts as bedrock.</summary>
    public sealed class TileGrid
    {
        public readonly int Width, Height;
        readonly TileType[] tiles;
        readonly byte[] ropes;

        public event Action<int, int> TileChanged;

        public TileGrid(int width, int height)
        {
            Width = width; Height = height;
            tiles = new TileType[width * height];
            ropes = new byte[width * height];
        }

        public TileGrid Clone()
        {
            var g = new TileGrid(Width, Height);
            Array.Copy(tiles, g.tiles, tiles.Length);
            Array.Copy(ropes, g.ropes, ropes.Length);
            if (basin != null)
            {
                g.basin = (byte[])basin.Clone();
                g.pools.AddRange(pools);
            }
            return g;
        }

        // ------------------------------------------------------------------ water (Drowned Grotto)
        // A pool is a basin of cells water can stand in (from its floor up to the highest the tide brings it) and the
        // height of its surface now. A cell is water while it is not solid and lies under that surface. The motor
        // reads it (PlayerMotor: swimming), so the route check sees the water exactly as the player meets it.

        /// <summary>One body of water: its surface now, how low and how high the tide takes it, and its tide's beat.</summary>
        public struct Pool
        {
            public float level, low, high;
            /// <summary>Seconds of one tide (low -> high -> low). 0 = it stays where it is (a boss moves it).</summary>
            public float period;
            /// <summary>Where in its tide it starts (0..1): pools side by side do not rise together.</summary>
            public float phase;
            public int xMin, xMax, yMin, yMax;
        }

        byte[] basin;           // 0 = no pool here, else the pool's index + 1
        readonly System.Collections.Generic.List<Pool> pools = new System.Collections.Generic.List<Pool>();

        public int PoolCount => pools.Count;
        public Pool GetPool(int i) => pools[i];
        public void SetPool(int i, Pool p) => pools[i] = p;

        /// <summary>A new pool over these basin cells (they must not belong to another), its surface at its low tide.</summary>
        public int AddPool(System.Collections.Generic.IList<UnityEngine.Vector2Int> cells, float low, float high, float period, float phase)
        {
            if (basin == null) basin = new byte[Width * Height];
            if (pools.Count >= 254 || cells == null || cells.Count == 0) return -1;
            int idx = pools.Count;
            var p = new Pool { level = low, low = low, high = Math.Max(low, high), period = period, phase = phase, xMin = int.MaxValue, yMin = int.MaxValue, xMax = int.MinValue, yMax = int.MinValue };
            foreach (var c in cells)
            {
                if (!InBounds(c.x, c.y)) continue;
                basin[c.y * Width + c.x] = (byte)(idx + 1);
                p.xMin = Math.Min(p.xMin, c.x); p.xMax = Math.Max(p.xMax, c.x); p.yMin = Math.Min(p.yMin, c.y); p.yMax = Math.Max(p.yMax, c.y);
            }
            pools.Add(p);
            runDirty = true;
            return idx;
        }

        // where the water of each cell's column stops going up: the top of the run of cells of the same pool, not rock
        // (above it: rock, or air that is no part of this pool - an air pocket under a ceiling). Worked out again when
        // a tile or a pool changes.
        short[] runTop;
        bool runDirty = true;

        int RunTop(int x, int y)
        {
            if (runDirty || runTop == null)
            {
                runDirty = false;
                if (runTop == null || runTop.Length != Width * Height) runTop = new short[Width * Height];
                for (int cx = 0; cx < Width; cx++)
                {
                    int cy = Height - 1;
                    while (cy >= 0)
                    {
                        int p = PoolAt(cx, cy);
                        if (p < 0 || IsSolid(cx, cy)) { runTop[cy * Width + cx] = (short)cy; cy--; continue; }
                        int top = cy + 1;           // this run (going down) of the same pool's open cells has its top here
                        while (cy >= 0 && PoolAt(cx, cy) == p && !IsSolid(cx, cy)) { runTop[cy * Width + cx] = (short)top; cy--; }
                    }
                }
            }
            return runTop[y * Width + x];
        }

        /// <summary>The pool whose basin holds this cell, or -1.</summary>
        public int PoolAt(int x, int y) => basin != null && InBounds(x, y) ? basin[y * Width + x] - 1 : -1;

        /// <summary>The height of the water's surface over this cell (its pool's level - or, where the water fills its
        /// column up to rock or to a pocket of air, the top of that), or -infinity where no pool is.</summary>
        public float SurfaceAt(int x, int y)
        {
            int p = PoolAt(x, y);
            if (p < 0) return float.NegativeInfinity;
            float level = pools[p].level;
            return IsSolid(x, y) ? level : Math.Min(level, RunTop(x, y));
        }

        /// <summary>This cell is (mostly) under water now.</summary>
        public bool IsWater(int x, int y) => !IsSolid(x, y) && y + 0.5f < SurfaceAt(x, y);

        /// <summary>The point lies under water now.</summary>
        public bool InWater(float x, float y)
        {
            int cx = (int)Math.Floor(x), cy = (int)Math.Floor(y);
            return !IsSolid(cx, cy) && y < SurfaceAt(cx, cy);
        }

        /// <summary>The surface of the water at a point: its own cell's pool, or the pool of the cell just below (a point
        /// a little above the water still knows where the water is). -infinity where none.</summary>
        public float SurfaceNear(float x, float y)
        {
            int cx = (int)Math.Floor(x), cy = (int)Math.Floor(y);
            float s = SurfaceAt(cx, cy);
            return float.IsNegativeInfinity(s) ? SurfaceAt(cx, cy - 1) : s;
        }

        /// <summary>Moves every pool that has a tide to where its tide is at this time (seconds). A pool rises a little
        /// faster than it falls and rests a moment at both ends.</summary>
        public void Tide(float time)
        {
            for (int i = 0; i < pools.Count; i++)
            {
                var p = pools[i];
                if (p.period <= 0f || p.high <= p.low) continue;
                float t = (time / p.period + p.phase) % 1f;
                // 0-.35 low, .35-.5 rising, .5-.8 high, .8-1 falling
                float k = t < 0.35f ? 0f : t < 0.5f ? (t - 0.35f) / 0.15f : t < 0.8f ? 1f : 1f - (t - 0.8f) / 0.2f;
                k = k * k * (3f - 2f * k);
                p.level = p.low + (p.high - p.low) * k;
                pools[i] = p;
            }
        }

        /// <summary>Every pool back at its low tide (where the route check measured it).</summary>
        public void LowTide()
        {
            for (int i = 0; i < pools.Count; i++) { var p = pools[i]; p.level = p.low; pools[i] = p; }
        }

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public TileType Get(int x, int y) => InBounds(x, y) ? tiles[y * Width + x] : TileType.Bedrock;

        public void Set(int x, int y, TileType t)
        {
            if (!InBounds(x, y)) return;
            int i = y * Width + x;
            if (tiles[i] == t) return;
            tiles[i] = t;
            runDirty = true;
            TileChanged?.Invoke(x, y);
        }

        /// <summary>Set without raising change events (used during generation).</summary>
        public void SetRaw(int x, int y, TileType t)
        {
            if (InBounds(x, y)) { tiles[y * Width + x] = t; runDirty = true; }
        }

        public static bool IsSolidType(TileType t) =>
            t == TileType.Dirt || t == TileType.Bedrock || t == TileType.ArrowTrap || t == TileType.GoldVein ||
            t == TileType.GemVein || t == TileType.VentBlock || t == TileType.Brick || t == TileType.Rubble;

        public bool IsSolid(int x, int y) => IsSolidType(Get(x, y));

        /// <summary>One-way surface you can stand on from above.</summary>
        public bool IsPlatformTop(int x, int y)
        {
            var t = Get(x, y);
            if (t == TileType.Platform) return true;
            if (t == TileType.Ladder && Get(x, y + 1) != TileType.Ladder) return true;
            return false;
        }

        public bool IsLadder(int x, int y) => Get(x, y) == TileType.Ladder;
        public bool HasRope(int x, int y) => InBounds(x, y) && ropes[y * Width + x] > 0;
        public bool IsClimbable(int x, int y) => Get(x, y) == TileType.Ladder || HasRope(x, y);
        public bool IsSpike(int x, int y) => Get(x, y) == TileType.Spikes;
        public bool IsEmpty(int x, int y) => Get(x, y) == TileType.Empty;

        public bool IsDestructible(int x, int y)
        {
            if (!InBounds(x, y)) return false;
            var t = Get(x, y);
            return t != TileType.Empty && t != TileType.Bedrock;
        }

        public void AddRope(int x, int y, int delta)
        {
            if (!InBounds(x, y)) return;
            int i = y * Width + x;
            int v = ropes[i] + delta;
            ropes[i] = (byte)Math.Max(0, Math.Min(255, v));
        }
    }
}
