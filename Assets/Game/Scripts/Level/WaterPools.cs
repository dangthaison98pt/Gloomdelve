using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Drowned Grotto: where the water stands in a level, and what lives in it.
    ///  - Basins: a stretch of floor shut in by rock at both ends fills with water, one to three rows deep, and as
    ///    deep again as the rock around it holds when the tide is in. Water never leaks: every row of a basin is
    ///    walled at both ends and stands on rock or on water.
    ///  - Pits: in a long plain floor, a pit is let into the rock and flooded (the tide moves it by a row).
    /// The tide rises and falls on a beat of its own in every pool (TileGrid.Tide). The route check measures every
    /// level at its low tide; the water only ever adds ways to go (whoever is in it swims), it never takes one away.
    /// The doors, the shop and the cells round them stay dry. Creatures of the water and whirlpools are set in the
    /// larger pools.
    /// </summary>
    public static class WaterPools
    {
        /// <summary>The id of the entity that draws the water and moves the tides (one per level that has water).</summary>
        public const string ViewId = "water";

        public static void Fill(LevelData d, AreaConfig area, Rng rng, System.Func<int, int, bool> inShop, float scale, HashSet<Vector2Int> templateWater = null)
        {
            bool marked = templateWater != null && templateWater.Count > 0;
            if (area == null || (area.poolChance <= 0f && area.pitChance <= 0f && !marked && !area.floodRooms)) return;
            var g = d.grid;
            int W = g.Width, H = g.Height;
            var taken = new HashSet<Vector2Int>();
            foreach (var sp in d.spawns) taken.Add(sp.cell);
            bool NearDoor(int x, int y)
            {
                foreach (var door in new[] { d.entrance, d.exit })
                    if (Mathf.Abs(x - door.x) <= 2 && y >= door.y - 1 && y <= door.y + 2) return true;
                return false;
            }
            bool Free(int x, int y) => x > 0 && y > 0 && x < W - 1 && y < H - 1 && !g.IsSolid(x, y) && !NearDoor(x, y) && !inShop(x, y) && g.PoolAt(x, y) < 0
                                       && !taken.Contains(new Vector2Int(x, y));

            // ---- flooded rooms: each row of rooms is one body of water up to a band of air under its ceilings
            if (area.floodRooms && d.roomRects != null) FloodRooms(d, area, rng);

            // ---- the pools drawn into the rooms (w in a room template), with as much tide as the rock round them holds
            if (marked) FromTemplate(g, templateWater, area, rng, Free);

            // ---- pits in long plain floors
            if (area.pitChance > 0f)
            {
                bool Plain(int x, int y)
                {
                    if (!g.IsEmpty(x, y) || !g.IsEmpty(x, y + 1) || !g.IsEmpty(x, y + 2) || !g.IsSolid(x, y - 1) || g.IsSpike(x - 1, y) || g.IsSpike(x + 1, y)) return false;
                    return !NearDoor(x, y) && !inShop(x, y) && !taken.Contains(new Vector2Int(x, y));
                }
                for (int y = 5; y < H - 3; y++)
                    for (int x = 2; x < W - 2; x++)
                    {
                        if (!Plain(x, y)) continue;
                        int end = x;
                        while (end + 1 < W - 2 && Plain(end + 1, y)) end++;
                        int len = end - x + 1;
                        // a long floor may take two pits, with firm ground between them
                        int at = x;
                        while (end - at + 1 >= 7 && rng.Chance(area.pitChance))
                        {
                            int room = end - at + 1;
                            int w = Mathf.Min(room - 4, rng.Range(3, 8));
                            int depth = rng.Range(2, 5);
                            int start = at + 2 + rng.Range(0, Mathf.Min(4, room - 4 - w + 1));
                            Carve(g, start, w, y, depth, area, rng);
                            at = start + w + 2;
                        }
                        x = end;
                    }
            }

            // ---- basins: floors shut in by rock
            if (area.poolChance > 0f)
            {
                for (int y = 2; y < H - 3; y++)
                {
                    int x = 1;
                    while (x < W - 1)
                    {
                        if (!Free(x, y) || !g.IsSolid(x, y - 1)) { x++; continue; }
                        int a = x;
                        while (x < W - 1 && Free(x, y) && g.IsSolid(x, y - 1)) x++;
                        int b = x - 1;
                        int width = b - a + 1;
                        if (g.IsSolid(a - 1, y) && g.IsSolid(b + 1, y) && width >= 2 && width <= 14 && rng.Chance(area.poolChance))
                            Basin(g, a, b, y, area, rng, Free);
                    }
                }
            }

            if (g.PoolCount == 0) return;
            d.spawns.Add(new SpawnPoint(ViewId, d.entrance));

            // what lives in the air (bats, spiders on their threads) is not set under the water: only in pockets of air
            d.spawns.RemoveAll(sp => (sp.id == "bat" || sp.id == "spider" || sp.id == "emberbat" || sp.id == "frostbat" || sp.id == "moth") && g.IsWater(sp.cell.x, sp.cell.y));

            // ---- what lives in the water
            for (int i = 0; i < g.PoolCount; i++)
            {
                var p = g.GetPool(i);
                var wet = new List<Vector2Int>();
                for (int y = p.yMin; y <= p.yMax; y++)
                    for (int x = p.xMin; x <= p.xMax; x++)
                        if (g.PoolAt(x, y) == i && !g.IsSolid(x, y) && y + 0.5f < p.low && !taken.Contains(new Vector2Int(x, y))) wet.Add(new Vector2Int(x, y));
                float depth = Mathf.Min(p.low, p.yMax + 1) - p.yMin;          // (at low tide)
                int cols = p.xMax - p.xMin + 1;
                if (wet.Count < 6 || depth < 1.3f) continue;
                // how many of each: by the size of the water (a small pool: by chance one; a flooded row of rooms: several)
                int Count(float chance, float perCells) => wet.Count < perCells ? (rng.Chance(chance * scale) ? 1 : 0) : Mathf.FloorToInt(wet.Count / perCells * chance * scale + rng.Value());
                var floor = wet.FindAll(c => g.IsSolid(c.x, c.y - 1));
                int whirls = cols >= 5 ? Count(area.whirlpoolChance, 320f) : 0;
                for (int k = 0; k < whirls && floor.Count > 0; k++)
                {
                    var c = floor[rng.Range(0, floor.Count)];
                    bool near = false;
                    foreach (var sp in d.spawns) if (sp.id == "whirlpool" && Mathf.Abs(sp.cell.x - c.x) + Mathf.Abs(sp.cell.y - c.y) < 12) { near = true; break; }
                    if (near || taken.Contains(c)) continue;
                    d.spawns.Add(new SpawnPoint("whirlpool", c)); taken.Add(c); floor.Remove(c); wet.Remove(c);
                }
                int fish = Count(area.piranhaChance, 90f);
                for (int k = 0; k < fish && wet.Count > 0; k++)
                {
                    var c = wet[rng.Range(0, wet.Count)]; wet.Remove(c);
                    d.spawns.Add(new SpawnPoint("piranha", c, rng.Chance(0.5f) ? -1 : 1)); taken.Add(c);
                }
                int jellies = Count(area.jellyChance, 70f);
                for (int k = 0; k < jellies && wet.Count > 0; k++)
                {
                    var c = wet[rng.Range(0, wet.Count)]; wet.Remove(c);
                    d.spawns.Add(new SpawnPoint("jelly", c)); taken.Add(c);
                }
            }
        }

        /// <summary>
        /// The flooded caves, as water really fills them: it rises from the bottom, row by row, up to the top rows of
        /// rooms (Flood Dry Rows stay dry, and so does the shop). Air that can still rise out (up to the dry rows) lets
        /// the water in; air that cannot - under a ceiling with no way up - is trapped there, and that pocket stays
        /// air for good: the places to breathe. So water never hangs over air, and every room whose top is closed
        /// keeps some air under it. All of it is one pool that stands still (no tide).
        /// </summary>
        static void FloodRooms(LevelData d, AreaConfig area, Rng rng)
        {
            var g = d.grid;
            int W = g.Width, H = g.Height;
            int ry = d.roomRects.GetLength(1);
            int dryRow = Mathf.Clamp(area.floodDryRows, 0, ry) - 1;
            int sea = dryRow >= 0 ? d.roomRects[0, dryRow].yMin + 1 : H - 1;      // the water stops at the floor of the dry rows
            foreach (var r in d.shopRects) sea = Mathf.Min(sea, r.yMin + 1);       // (and below the shop's floor)
            var water = new bool[W * H];
            var trapped = new bool[W * H];
            var q = new Queue<int>();
            bool Open(int x, int y) => x > 0 && y > 0 && x < W - 1 && y < H - 1 && !g.IsSolid(x, y);
            for (int level = 1; level < sea; level++)
            {
                // the water reaches this row: every open cell of it becomes water - except air already trapped
                for (int x = 1; x < W - 1; x++) { int i = level * W + x; if (Open(x, level) && !trapped[i]) water[i] = true; }
                // air that can no longer rise out to the dry rows is trapped where it is
                var seen = new bool[W * H];
                for (int s = 0; s < W * H; s++)
                {
                    int sx = s % W, sy = s / W;
                    if (seen[s] || water[s] || trapped[s] || !Open(sx, sy) || sy <= level) continue;
                    var comp = new List<int>(); bool free = false;
                    q.Clear(); q.Enqueue(s); seen[s] = true;
                    while (q.Count > 0)
                    {
                        int i = q.Dequeue(), x = i % W, y = i / W;
                        comp.Add(i);
                        if (y >= sea) free = true;
                        foreach (var (nx, ny) in new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) })
                        {
                            if (!Open(nx, ny)) continue;
                            int n = ny * W + nx;
                            if (seen[n] || water[n]) continue;
                            seen[n] = true; q.Enqueue(n);
                        }
                    }
                    if (!free) foreach (int i in comp) trapped[i] = true;
                }
            }
            var cells = new List<Vector2Int>();
            for (int i = 0; i < W * H; i++) if (water[i]) cells.Add(new Vector2Int(i % W, i / W));
            if (cells.Count > 0) g.AddPool(cells, H + 5f, H + 5f, 0f, 0f);       // (its surface is wherever its water meets air or rock)

            // how far any water in a room lies from air to breathe (swimming through the water, from a cell of it with air
            // just above): the generator makes a level again where that is more than a breath (AreaConfig.maxDive)
            var dist = new int[W * H];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;
            q.Clear();
            for (int i = 0; i < W * H; i++)
            {
                if (!water[i]) continue;
                int x = i % W, y = i / W;
                if (Open(x, y + 1) && !water[i + W]) { dist[i] = 0; q.Enqueue(i); }
            }
            while (q.Count > 0)
            {
                int i = q.Dequeue(), x = i % W, y = i / W;
                foreach (var (nx, ny) in new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) })
                {
                    if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                    int n = ny * W + nx;
                    if (!water[n] || dist[n] >= 0) continue;
                    dist[n] = dist[i] + 1; q.Enqueue(n);
                }
            }
            int longest = 0;
            int rx = d.roomRects.GetLength(0);
            for (int ryi = 0; ryi < ry; ryi++)
                for (int rxi = 0; rxi < rx; rxi++)
                {
                    if (d.roomSolid != null && d.roomSolid[rxi, ryi]) continue;
                    var r = d.roomRects[rxi, ryi];
                    for (int y = r.yMin; y < r.yMax; y++)
                        for (int x = r.xMin; x < r.xMax; x++)
                        {
                            int i = y * W + x;
                            if (!water[i]) continue;
                            longest = Mathf.Max(longest, dist[i] < 0 ? 999 : dist[i]);      // (water with no air anywhere along it: never)
                        }
                }
            d.longestDive = longest;
        }

        static float Period(AreaConfig area, Rng rng) => area.tidePeriod > 0f ? area.tidePeriod * rng.Range(0.85f, 1.2f) : 0f;

        /// <summary>A pit let into the floor at row y (the floor's own row is y-1): 'depth' rows of rock become water.</summary>
        static void Carve(TileGrid g, int x0, int w, int y, int depth, AreaConfig area, Rng rng)
        {
            // the rock to take out must be plain rock, walled by rock at both ends and standing on rock
            for (int k = 1; k <= depth; k++)
            {
                for (int x = x0; x < x0 + w; x++)
                {
                    var t = g.Get(x, y - k);
                    if (t != TileType.Dirt && t != TileType.GoldVein && t != TileType.GemVein && t != TileType.Brick) return;
                    if (g.PoolAt(x, y - k) >= 0) return;
                }
                if (!g.IsSolid(x0 - 1, y - k) || !g.IsSolid(x0 + w, y - k)) return;
            }
            for (int x = x0; x < x0 + w; x++) if (!g.IsSolid(x, y - depth - 1)) return;
            var cells = new List<Vector2Int>();
            for (int k = 1; k <= depth; k++)
                for (int x = x0; x < x0 + w; x++) { g.SetRaw(x, y - k, TileType.Empty); cells.Add(new Vector2Int(x, y - k)); }
            // full to a little under the brim when the tide is in, a row lower when it is out
            g.AddPool(cells, y - 1.1f, y - 0.15f, Period(area, rng), rng.Value());
        }

        /// <summary>Water in a floor shut in by rock (a..b at row y), as deep as wanted and the rock allows.</summary>
        static void Basin(TileGrid g, int a, int b, int y, AreaConfig area, Rng rng, System.Func<int, int, bool> free)
        {
            var rows = new List<(int a, int b)> { (a, b) };
            int wantLow = rng.Range(1, 4), wantHigh = wantLow + rng.Range(0, Mathf.Max(0, area.tideRows) + 1);
            var mine = new HashSet<Vector2Int>();
            for (int x = a; x <= b; x++) mine.Add(new Vector2Int(x, y));
            while (rows.Count < wantHigh)
            {
                int yy = y + rows.Count;
                var (pa, pb) = rows[rows.Count - 1];
                // the row above: every cell over the one below must be free, and it widens until rock walls it in
                bool ok = true;
                for (int x = pa; x <= pb && ok; x++) if (!free(x, yy)) ok = false;
                if (!ok) break;
                int na = pa, nb = pb;
                while (ok && !g.IsSolid(na - 1, yy))
                {
                    na--;
                    if (!free(na, yy) || !(g.IsSolid(na, yy - 1) || mine.Contains(new Vector2Int(na, yy - 1)))) ok = false;
                }
                while (ok && !g.IsSolid(nb + 1, yy))
                {
                    nb++;
                    if (!free(nb, yy) || !(g.IsSolid(nb, yy - 1) || mine.Contains(new Vector2Int(nb, yy - 1)))) ok = false;
                }
                if (!ok || nb - na + 1 > 16) break;
                rows.Add((na, nb));
                for (int x = na; x <= nb; x++) mine.Add(new Vector2Int(x, yy));
            }
            int low = Mathf.Min(wantLow, rows.Count), high = Mathf.Min(wantHigh, rows.Count);
            // there must be air over the water at its highest: somewhere along its top row, two free cells above it
            bool Air(int n)
            {
                var (ta, tb) = rows[n - 1];
                for (int x = ta; x <= tb; x++) if (!g.IsSolid(x, y + n) && !g.IsSolid(x, y + n + 1)) return true;
                return false;
            }
            while (high > low && !Air(high)) high--;
            if (!Air(low)) return;
            var cells = new List<Vector2Int>();
            for (int k = 0; k < high; k++) for (int x = rows[k].a; x <= rows[k].b; x++) cells.Add(new Vector2Int(x, y + k));
            g.AddPool(cells, y + low - 0.1f, y + high - 0.1f, high > low ? Period(area, rng) : 0f, rng.Value());
        }

        /// <summary>The pools of the room templates: touching 'w' cells make one (with what stands between them in a row);
        /// its surface just under the top of its highest row, and the tide may lift it as far as the rock round it holds.</summary>
        static void FromTemplate(TileGrid g, HashSet<Vector2Int> marks, AreaConfig area, Rng rng, System.Func<int, int, bool> free)
        {
            var seen = new HashSet<Vector2Int>();
            foreach (var start in marks)
            {
                if (seen.Contains(start) || g.IsSolid(start.x, start.y)) continue;
                var group = new HashSet<Vector2Int>();
                var q = new Queue<Vector2Int>();
                q.Enqueue(start); seen.Add(start);
                while (q.Count > 0)
                {
                    var c = q.Dequeue();
                    group.Add(c);
                    foreach (var n in new[] { c + Vector2Int.left, c + Vector2Int.right, c + Vector2Int.up, c + Vector2Int.down })
                        if (marks.Contains(n) && !g.IsSolid(n.x, n.y) && seen.Add(n)) q.Enqueue(n);
                }
                int bottom = int.MaxValue, top = int.MinValue;
                var rows = new Dictionary<int, (int a, int b)>();
                foreach (var c in group)
                {
                    bottom = Mathf.Min(bottom, c.y); top = Mathf.Max(top, c.y);
                    rows[c.y] = rows.TryGetValue(c.y, out var r) ? (Mathf.Min(r.a, c.x), Mathf.Max(r.b, c.x)) : (c.x, c.x);
                }
                var cells = new List<Vector2Int>();
                var mine = new HashSet<Vector2Int>();
                foreach (var kv in rows)
                    for (int x = kv.Value.a; x <= kv.Value.b; x++)
                        if (!g.IsSolid(x, kv.Key) && g.PoolAt(x, kv.Key) < 0) { var c = new Vector2Int(x, kv.Key); cells.Add(c); mine.Add(c); }
                if (cells.Count == 0) continue;
                // the tide: rows above the water, as long as rock walls them in and they stand on rock or water
                int extra = 0, want = rng.Range(0, Mathf.Max(0, area.tideRows) + 1);
                var (pa, pb) = rows[top];
                while (extra < want)
                {
                    int yy = top + extra + 1;
                    bool ok = true;
                    for (int x = pa; x <= pb && ok; x++) if (!free(x, yy)) ok = false;
                    int na = pa, nb = pb;
                    while (ok && !g.IsSolid(na - 1, yy)) { na--; if (!free(na, yy) || !(g.IsSolid(na, yy - 1) || mine.Contains(new Vector2Int(na, yy - 1)))) ok = false; }
                    while (ok && !g.IsSolid(nb + 1, yy)) { nb++; if (!free(nb, yy) || !(g.IsSolid(nb, yy - 1) || mine.Contains(new Vector2Int(nb, yy - 1)))) ok = false; }
                    if (!ok || nb - na + 1 > 16) break;
                    // air over it at its highest
                    bool air = false;
                    for (int x = na; x <= nb; x++) if (!g.IsSolid(x, yy + 1) && !g.IsSolid(x, yy + 2)) air = true;
                    if (!air) break;
                    for (int x = na; x <= nb; x++) { var c = new Vector2Int(x, yy); cells.Add(c); mine.Add(c); }
                    pa = na; pb = nb; extra++;
                }
                // (the tide moves every such pool a little within its own rows, and higher where the rock lets it)
                g.AddPool(cells, top + 0.35f, top + extra + 0.85f, Period(area, rng), rng.Value());
            }
        }

        /// <summary>
        /// A hand-made level's water: 'a' cells are water, ':' cells are dry basin the water may rise into (a boss
        /// raises it). Touching cells of both make one pool; its surface lies over the highest 'a'.
        /// </summary>
        public static void FromMarks(LevelData d, HashSet<Vector2Int> water, HashSet<Vector2Int> basin, float period = 0f)
        {
            if (water.Count == 0) return;
            var g = d.grid;
            var all = new HashSet<Vector2Int>(water);
            all.UnionWith(basin);
            // what stands in a row of basin (a door, the boss's mark) is part of it too: the free cells between two
            // marked ones in the same row
            var byRow = new Dictionary<int, (int a, int b)>();
            foreach (var c in all) byRow[c.y] = byRow.TryGetValue(c.y, out var r) ? (Mathf.Min(r.a, c.x), Mathf.Max(r.b, c.x)) : (c.x, c.x);
            foreach (var kv in byRow)
                for (int x = kv.Value.a; x <= kv.Value.b; x++)
                    if (!g.IsSolid(x, kv.Key)) all.Add(new Vector2Int(x, kv.Key));
            var seen = new HashSet<Vector2Int>();
            foreach (var start in water)
            {
                if (seen.Contains(start)) continue;
                var group = new List<Vector2Int>();
                var q = new Queue<Vector2Int>();
                q.Enqueue(start); seen.Add(start);
                int topWet = start.y, top = start.y;
                while (q.Count > 0)
                {
                    var c = q.Dequeue();
                    group.Add(c);
                    if (water.Contains(c)) topWet = Mathf.Max(topWet, c.y);
                    top = Mathf.Max(top, c.y);
                    foreach (var n in new[] { c + Vector2Int.left, c + Vector2Int.right, c + Vector2Int.up, c + Vector2Int.down })
                        if (all.Contains(n) && seen.Add(n)) q.Enqueue(n);
                }
                g.AddPool(group, topWet + 0.9f, top + 0.9f, period, 0f);
            }
            if (g.PoolCount > 0) d.spawns.Add(new SpawnPoint(ViewId, d.entrance));
        }
    }
}
