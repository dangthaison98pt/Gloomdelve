using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Drowned Grotto boss: the Deepjaw, a great anglerfish with a lantern on its brow, in a flooded pit between two
    /// banks. Under the water nothing reaches it; it has to be made to come out. Its moves (random order, never the
    /// same twice running) are all about the water:
    ///  - Lunge (twice as often as the rest): its lantern breaks the surface where it will come up (the warning), and
    ///    it leaps out in an arc through the spot where the player is - and it bites.
    ///    Coming down on a bank, it lies stranded there a moment, flapping, and must flop back to the water: the
    ///    opening. In the air and stranded it can be struck.
    ///  - Shock: its lantern glows, then the whole pool is charged: whoever is in the water takes 2. It is half out
    ///    of the water while it glows - strike it from the bank, not from the water. (With nobody in the water it
    ///    spits instead.)
    ///  - Spout: it rears out of the water and spits a fan of water at the player.
    ///  - Surge: it dives, and the water rises over the banks; it hunts whoever swims in it until the water falls
    ///    again. The ledges high on the walls stay dry.
    ///  - Whirl (under half its health): it stirs up a whirlpool at the bottom of its pit for a while.
    /// Under half its health it lunges twice in a row. Stomped too often it throws the player off.
    /// (A body of rings that follows the head is still supported - segments, bodySprite - but the anglerfish has none.)
    /// </summary>
    public class Deepjaw : Boss
    {
        public float actionGap = 1.5f;
        [Header("Lunge")]
        public float lurkSpeed = 6f;
        [Tooltip("Seconds its lantern shows where it will come up: the warning.")] public float finTime = 0.8f;
        public float leapGravity = 30f;
        [Tooltip("How high over the player its arc passes, at least.")] public float leapClear = 0.6f;
        [Tooltip("Seconds it lies stranded on a bank: the opening.")] public float strandTime = 2.2f;
        public float crawlSpeed = 3.5f;
        [Header("Shock")]
        public float shockTell = 1.0f;
        public int shockDamage = 2;
        [Header("Spout")]
        public float spoutTell = 0.5f;
        public int spoutShots = 3;
        public float spoutSpread = 14f;
        public float spoutSpeed = 8f;
        public string spoutId = "watershot";
        [Header("Surge")]
        public float surgeRise = 1.5f, surgeHold = 5.5f, surgeFall = 1.5f;
        public float huntSpeed = 4.2f;
        public float surgeCooldown = 14f;
        [Header("Whirl")]
        public string whirlId = "whirlpool";
        [Header("Jellyfish")]
        public string jellyId = "jelly";
        [Tooltip("At most this many of its jellyfish at once.")] public int maxJellies = 4;
        public float whirlLife = 7f;
        [Header("Looks")]
        [Tooltip("Head: 0 jaws shut, 1 jaws open, 2 glowing (the shock).")] public Sprite[] headFrames;
        public Sprite bodySprite, tailSprite, finSprite;
        public int segments = 9;
        public float segmentGap = 0.55f;
        [Tooltip("Damage of its body to whoever it touches while it is out of the water in a leap.")] public int bodyDamage = 2;

        enum State { Lurk, Fin, Leap, Stranded, Crawl, ShockTell, Shock, SpoutTell, SurgeRise, Hunt, SurgeFall, Idle }
        State state;
        float timer, surgeTimer;
        // the surge: while the water stands high it hunts swimmers, and leaps at whoever keeps out of the water
        bool surgeOn;
        float surgeLeft, huntLunge;
        [Tooltip("While the water is up: seconds between two leaps at a player who keeps out of it.")] public float huntLungeEvery = 1.7f;
        int poolIdx = -1, pitMin, pitMax, lungesLeft;
        float apexY, landY, leapVx, launchX;
        bool lunged;
        Vector2 lurkTo;
        Vector2[] seg;          // where each ring of its body is: a chain, every ring a fixed step behind the one before
        readonly List<SpriteRenderer> parts = new List<SpriteRenderer>();
        SpriteRenderer fin;

        static readonly Color Water = new Color(0.6f, 0.85f, 1f);
        static readonly Color Spark = new Color(0.75f, 0.95f, 1f);

        /// <summary>Under the water: nothing reaches it.</summary>
        public bool Hidden
        {
            get
            {
                if (state == State.Leap || state == State.Stranded || state == State.Crawl || state == State.ShockTell || state == State.SpoutTell) return false;
                return World.Grid.InWater(pos.x, pos.y + size.y * 0.6f);
            }
        }
        public bool Leaping => state == State.Leap;
        public bool Stranded => state == State.Stranded || state == State.Crawl;
        public bool Surging => state == State.SurgeRise || state == State.Hunt || state == State.SurgeFall;
        public bool Glowing => state == State.ShockTell;
        /// <summary>Times the pool has been charged (tests).</summary>
        public int Shocks { get; private set; }
        public override bool Attacking => state == State.Leap || (state == State.Hunt && Target != null && (Target.Center - Center).sqrMagnitude < 2.2f);
        public override bool IsStompable => stompable && !Hidden;
        public override bool CanBeHitByItems => !Dead && !Hidden;

        TileGrid G => World.Grid;
        TileGrid.Pool Pool => G.GetPool(poolIdx);
        float Surface => poolIdx >= 0 ? Pool.level : pos.y + 1f;

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (Dead) return;
            var g = G;
            poolIdx = g.PoolAt(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y));
            if (poolIdx < 0) poolIdx = g.PoolAt(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y) - 1);
            if (poolIdx >= 0)
            {
                var p = Pool;
                pitMin = int.MaxValue; pitMax = int.MinValue;
                for (int x = p.xMin; x <= p.xMax; x++)
                    if (g.PoolAt(x, p.yMin) == poolIdx && !g.IsSolid(x, p.yMin)) { pitMin = Mathf.Min(pitMin, x); pitMax = Mathf.Max(pitMax, x); }
                pos = new Vector2((pitMin + pitMax + 1) * 0.5f, p.yMin + 0.4f);
            }
            prevPos = pos;
            state = State.Lurk; timer = 1.8f;
            surgeTimer = surgeCooldown * 0.5f;
            if (sr != null && headFrames != null && headFrames.Length > 0) sr.sprite = headFrames[0];
            BuildBody();
        }

        protected override void OnDespawn()
        {
            base.OnDespawn();
            if (poolIdx >= 0 && World != null && World.Grid != null) { var p = Pool; p.level = p.low; G.SetPool(poolIdx, p); }
        }

        void BuildBody()
        {
            for (int i = 0; i < segments; i++)
            {
                var go = new GameObject("Segment" + i);
                go.transform.SetParent(transform.parent, false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = i == segments - 1 && tailSprite != null ? tailSprite : bodySprite;
                if (sr != null) { r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder - 1 - i; }      // (the nearer the head, the more in front)
                float s = Mathf.Lerp(1f, 0.55f, i / (float)Mathf.Max(1, segments - 1));
                go.transform.localScale = new Vector3(s, s, 1f);
                parts.Add(r);
            }
            if (finSprite != null)
            {
                var fg = new GameObject("Fin");
                fg.transform.SetParent(transform.parent, false);
                fin = fg.AddComponent<SpriteRenderer>();
                fin.sprite = finSprite;
                if (sr != null) { fin.sharedMaterial = sr.sharedMaterial; fin.sortingOrder = 31; }
                fin.enabled = false;
            }
            seg = new Vector2[segments];
            for (int i = 0; i < segments; i++) seg[i] = Center + new Vector2(-facing * (0.9f + i * segmentGap), 0f);
        }

        void OnDestroy()
        {
            foreach (var r in parts) if (r != null) Destroy(r.gameObject);
            if (fin != null) Destroy(fin.gameObject);
        }

        // ------------------------------------------------------------------ where things are

        float GroundAt(float x)
        {
            var g = G;
            int cx = Mathf.Clamp(Mathf.FloorToInt(x), 1, g.Width - 2);
            if (g.InWater(x, Surface - 0.5f)) return Surface - 0.3f;           // over water (the pit, or the banks under the surge): into it
            int y = Mathf.FloorToInt(Surface + 2f);
            while (y > 0 && !g.IsSolid(cx, y - 1)) y--;
            return y;
        }

        bool OverPit(float x) { int cx = Mathf.FloorToInt(x); return cx >= pitMin && cx <= pitMax; }

        /// <summary>Swims towards a point through the water, never out of it, never through rock.</summary>
        void SwimTo(Vector2 to, float speed, float dt)
        {
            var d = to - Center;
            vel = d.magnitude > 0.05f ? d.normalized * Mathf.Min(speed, d.magnitude / dt) : Vector2.zero;
            var b = new Body { pos = pos, vel = vel, hw = size.x * 0.5f, h = size.y };
            BodyPhysics.Move(G, ref b, dt, true);
            pos = b.pos;
            if ((b.hitLeft || b.hitRight) && to.y > Center.y - 1f)
            {
                // a wall in the way (the side of its pit): up first, over it
                var up = new Body { pos = pos, vel = new Vector2(0f, speed), hw = size.x * 0.5f, h = size.y };
                BodyPhysics.Move(G, ref up, dt, true);
                pos = up.pos;
            }
            float top = Surface - size.y - 0.15f;
            if (pos.y > top) SinkTo(top, dt);      // (back under after a leap: it sinks in, it does not jump down)
            if (poolIdx >= 0 && pos.y < Pool.yMin + 0.05f) pos.y = Pool.yMin + 0.05f;
            if (Mathf.Abs(vel.x) > 0.3f) facing = vel.x > 0f ? 1 : -1;
            // down in its pit, all of its picture stays inside it (it is broader than what can be struck)
            if (Center.y < Pool.low) pos.x = Mathf.MoveTowards(pos.x, PitX(pos.x), 6f * dt);
        }

        /// <summary>Down towards a height, but never into rock: over a bank it comes to rest on the bank.</summary>
        void SinkTo(float y, float dt)
        {
            var b = new Body { pos = pos, vel = new Vector2(0f, -Mathf.Min(9f, (pos.y - y) / dt)), hw = size.x * 0.5f, h = size.y };
            BodyPhysics.Move(G, ref b, dt, true);
            pos = b.pos;
        }

        /// <summary>Half of how broad it is drawn: its picture reaches a little past what can be struck.</summary>
        float Half => size.x * 0.5f + 0.35f;
        float PitX(float x) => Mathf.Clamp(x, pitMin + Half, pitMax + 1f - Half);

        // ------------------------------------------------------------------ the fight

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead || poolIdx < 0) return;
            surgeTimer -= dt;
            if (surgeOn && (state == State.Hunt || state == State.Fin || state == State.Leap)) surgeLeft -= dt;
            if (surgeOn && state != State.SurgeRise && state != State.Hunt && state != State.SurgeFall && state != State.Fin && state != State.Leap)
            {
                // a surge broken off half way (anything but its own moves): the water still goes back down
                var pl = Pool;
                pl.level = Mathf.MoveTowards(pl.level, pl.low, (pl.high - pl.low) / surgeFall * dt);
                if (pl.level <= pl.low + 0.001f) surgeOn = false;
                G.SetPool(poolIdx, pl);
            }
            if (HoldCounterPose(dt, false)) { MoveBody(dt); return; }
            var p = Target;
            timer -= dt;
            switch (state)
            {
                case State.Lurk:
                {
                    // under the water, moving to where it will come up next (below the player, a few steps off)
                    float want = p != null ? PitX(p.pos.x - (p.pos.x > Center.x ? 3f : -3f)) : (pitMin + pitMax) * 0.5f;
                    float depth = Mathf.Max(Pool.yMin + 0.4f, Surface - 2.2f);
                    SwimTo(new Vector2(want, depth), lurkSpeed, dt);
                    if (timer <= 0f && p != null) Choose(p);
                    break;
                }
                case State.Fin:
                    // it swims up under the surface to where it will come out: its lantern breaks the surface there
                    SwimTo(new Vector2(launchX, Surface), lurkSpeed * 1.3f, dt);
                    pos.y = Mathf.MoveTowards(pos.y, Surface - size.y + 0.2f, 3f * dt);      // (high enough that its lantern and back break the surface)
                    if (World.Frame % 5 == 0) Fx.Splash(new Vector2(LanternAt().x, Surface), 1);
                    // (it leaps once it is there - or from where it has got to, if it is slow getting there)
                    if (timer <= 0f && (Mathf.Abs(pos.x - launchX) < 0.6f || timer < -0.8f)) StartLeap(p);
                    break;
                case State.Leap:
                {
                    vel.y -= leapGravity * dt;
                    pos += vel * dt;
                    facing = vel.x >= 0f ? 1 : -1;
                    if (World.Frame % 3 == 0) Fx.Bubbles(Center, 1);
                    landY = GroundAt(pos.x);
                    if (vel.y < 0f && pos.y <= landY)
                    {
                        pos.y = landY;
                        if (G.InWater(pos.x, landY + 0.2f))
                        {
                            Splash();
                            if (surgeOn) { state = State.Hunt; vel = Vector2.zero; }
                            else { state = State.Lurk; timer = Rest(actionGap * 0.5f); if (lungesLeft > 0 && p != null) { lungesLeft--; Lunge(p); } }
                        }
                        else
                        {
                            Fx.Shake(0.5f); Fx.Dust(pos, 10); Sfx.Play("thud", pos, 1f, 0.6f);
                            Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.5f), "STRANDED", Water, strandTime * 0.7f);
                            state = State.Stranded; timer = strandTime; vel = Vector2.zero; lungesLeft = 0;
                        }
                    }
                    if (pos.x < 1f + Half || pos.x > G.Width - 1f - Half) { pos.x = Mathf.Clamp(pos.x, 1f + Half, G.Width - 1f - Half); vel.x = 0f; }      // (all of it clear of the walls)
                    break;
                }
                case State.Stranded:
                    // flopping on the rock
                    vel = Vector2.zero;
                    if (World.Frame % 20 == 0) facing = -facing;
                    if (timer <= 0f) { state = State.Crawl; facing = pos.x < (pitMin + pitMax) * 0.5f ? 1 : -1; }
                    break;
                case State.Crawl:
                {
                    float edge = facing > 0 ? pitMin + 0.5f : pitMax + 0.5f;
                    pos.x = Mathf.MoveTowards(pos.x, edge, crawlSpeed * dt);
                    pos.y = GroundAt(pos.x);
                    if (OverPit(pos.x)) { Splash(); state = State.Lurk; timer = Rest(actionGap * 0.6f); }
                    break;
                }
                case State.ShockTell:
                    vel = Vector2.zero;
                    pos.y = Mathf.MoveTowards(pos.y, Surface - size.y * 0.35f, 6f * dt);
                    if (World.Frame % 4 == 0) Fx.Sparks(Center, Spark, 2, 3f);
                    if (timer <= 0f) Discharge();
                    break;
                case State.Shock:
                    if (World.Frame % 2 == 0) SparkSurface();
                    if (timer <= 0f) { state = State.Lurk; timer = Rest(actionGap); }
                    break;
                case State.SpoutTell:
                {
                    // it rears right out of the water at the edge of its pit nearest the player: what it spits clears the bank
                    vel = Vector2.zero;
                    float edgeX = p != null ? PitX(p.pos.x) : pos.x;
                    pos.x = Mathf.MoveTowards(pos.x, edgeX, lurkSpeed * dt);
                    pos.y = Mathf.MoveTowards(pos.y, Surface + 0.35f, 8f * dt);
                    if (p != null) facing = p.pos.x > pos.x ? 1 : -1;
                    if (timer <= 0f)
                    {
                        if (p != null) FanAt(new Vector2(pos.x + facing * size.x * 0.4f, pos.y + size.y * 0.7f), p.Center, spoutShots, spoutSpread, spoutSpeed, spoutId);
                        Sfx.Play("splash", pos, 1f, 1.3f);
                        state = State.Lurk; timer = Rest(actionGap);
                    }
                    break;
                }
                case State.SurgeRise:
                case State.Hunt:
                case State.SurgeFall:
                    TickSurge(dt, p);
                    break;
            }
            MoveBody(dt);
            if (state == State.Leap) BodyBites(p);
        }

        void Choose(PlayerController p)
        {
            bool low = HealthFraction <= 0.5f;
            // lunge (twice as often), shock, spout, surge, its jellyfish, and under half health the whirl
            int[] moves = low ? new[] { 0, 0, 1, 2, 3, 5, 4 } : new[] { 0, 0, 1, 2, 3, 5 };
            int kind = moves[NextMove(moves)];
            if (kind == 3 && surgeTimer > 0f) kind = 0;
            if (kind == 5 && CountAlive<Jelly>() >= maxJellies) kind = 2;
            switch (kind)
            {
                case 0: lungesLeft = low ? 1 : 0; Lunge(p); break;
                case 1 when !G.InWater(p.pos.x, p.pos.y + p.size.y * 0.4f):
                    state = State.SpoutTell; timer = spoutTell; Tell(); break;      // (nobody in the water: nothing to charge)
                case 1: state = State.ShockTell; timer = low ? shockTell * 0.8f : shockTell; Tell(); Sfx.Play("zap", pos, 0.5f, 0.6f); break;
                case 2: state = State.SpoutTell; timer = spoutTell; Tell(); break;
                case 5: CallJellies(p, low ? 3 : 2); state = State.Lurk; timer = Rest(actionGap); break;
                case 3: surgeOn = true; state = State.SurgeRise; timer = surgeRise; surgeTimer = surgeCooldown; Tell(); Sfx.Play("rumble", pos, 1f, 0.7f); Sfx.Play("eel", pos); break;
                default:
                {
                    var w = World.SpawnById(whirlId, new Vector2((pitMin + pitMax + 1) * 0.5f, Pool.yMin)) as Whirlpool;
                    if (w != null) w.life = whirlLife;
                    Sfx.Play("swirl", pos, 1f, 0.8f);
                    state = State.Lurk; timer = Rest(actionGap);
                    break;
                }
            }
        }

        /// <summary>Its jellyfish: they rise out of the depths of its pit around the player (a few steps off, in the water).</summary>
        void CallJellies(PlayerController p, int n)
        {
            var g = G;
            var spots = new List<Vector2Int>();
            var pl = Pool;
            for (int y = pl.yMin; y <= pl.yMax; y++)
                for (int x = pl.xMin; x <= pl.xMax; x++)
                {
                    if (!g.IsWater(x, y) || !g.IsWater(x, y + 1)) continue;
                    float d = Mathf.Abs(x + 0.5f - p.pos.x);
                    if (d >= 2.5f && d <= 8f) spots.Add(new Vector2Int(x, y));
                }
            for (int i = 0; i < n && spots.Count > 0 && CountAlive<Jelly>() < maxJellies; i++)
            {
                var c = spots[Random.Range(0, spots.Count)];
                spots.RemoveAll(s => Mathf.Abs(s.x - c.x) < 2);
                var e = World.SpawnById(jellyId, new Vector2(c.x + 0.5f, c.y));
                if (e is Enemy en) en.summoned = true;
                Fx.Bubbles(new Vector2(c.x + 0.5f, c.y + 0.4f), 6);
            }
            Tell();
            Sfx.Play("swirl", pos, 0.7f, 1.4f);
            JelliesCalled++;
        }

        /// <summary>How many times it has called its jellyfish (tests).</summary>
        public int JelliesCalled { get; private set; }
        /// <summary>Calls its jellyfish right now (tests).</summary>
        public void JelliesNow() { var p = Target; if (p != null) CallJellies(p, 2); }

        void Lunge(PlayerController p)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            launchX = PitX(p.pos.x + side * Random.Range(2.5f, 4f));
            if (Mathf.Abs(launchX - p.pos.x) < 1.5f) launchX = PitX(p.pos.x - side * 3f);
            state = State.Fin; timer = finTime;
            Tell();
            Sfx.Play("eel", pos, 0.7f, 1.2f);
        }

        /// <summary>
        /// Out of the water in an arc that rises above the player and comes down through where they are (its head at
        /// their height as it passes them), then on until it meets the water or the rock.
        /// </summary>
        void StartLeap(PlayerController p)
        {
            float px = p != null ? p.pos.x : (pitMin + pitMax) * 0.5f;
            float hitY = p != null ? p.pos.y - 0.1f : Surface + 1f;            // where its head is as it passes them
            // from where it is: it does not jump about (StartLeap only comes once it has swum up to the place)
            launchX = pos.x;
            float y0 = pos.y;
            apexY = Mathf.Min(Mathf.Max(hitY + 1.6f + leapClear, Surface + 2.2f), G.Height - 2.5f - size.y);
            float vy = Mathf.Sqrt(2f * leapGravity * Mathf.Max(0.5f, apexY - y0));
            float tUp = vy / leapGravity;
            float tDown = Mathf.Sqrt(2f * Mathf.Max(0.05f, apexY - hitY) / leapGravity);
            leapVx = (px - launchX) / Mathf.Max(0.25f, tUp + tDown);
            vel = new Vector2(leapVx, vy);
            state = State.Leap;
            Splash();
            Sfx.Play("boss_roar_big", pos, 1f, 0.8f);
        }

        void Splash()
        {
            Fx.Splash(new Vector2(pos.x, Surface), 14);
            Sfx.Play("splash", pos, 1f, 0.7f);
        }

        void Discharge()
        {
            state = State.Shock; timer = 0.5f;
            Shocks++;
            Sfx.Play("zap", pos, 1f);
            Fx.Shake(0.4f);
            LevelLighting.Flash(Center, Spark, 12f, 1.6f, 0.4f);
            var p = Target;
            if (p != null && G.InWater(p.pos.x, p.pos.y + p.size.y * 0.4f) && G.PoolAt(Mathf.FloorToInt(p.pos.x), Mathf.FloorToInt(p.pos.y + p.size.y * 0.4f)) == poolIdx)
            {
                Fx.Sparks(p.Center, Spark, 14, 5f);
                p.TakeDamage(new DamageInfo(shockDamage, DamageType.Contact, this, new Vector2(0f, 8f), displayName));
            }
        }

        void SparkSurface()
        {
            var pl = Pool;
            float x = Random.Range(pl.xMin + 0.5f, pl.xMax + 0.5f);
            float y = Random.Range(pl.yMin + 0.3f, pl.level - 0.1f);
            if (G.InWater(x, y)) Fx.Sparks(new Vector2(x, y), Spark, 2, 3f);
        }

        void TickSurge(float dt, PlayerController p)
        {
            var pl = Pool;
            if (state == State.SurgeRise)
            {
                pl.level = Mathf.MoveTowards(pl.level, pl.high, (pl.high - pl.low) / surgeRise * dt);
                if (World.Frame % 4 == 0) Fx.Bubbles(new Vector2(Random.Range(pl.xMin + 0.5f, pl.xMax + 0.5f), pl.yMin + 0.3f), 2);
                if (timer <= 0f) { pl.level = pl.high; state = State.Hunt; surgeLeft = surgeHold; huntLunge = 0.9f; }
            }
            else if (state == State.Hunt)
            {
                if (surgeLeft <= 0f) { state = State.SurgeFall; timer = surgeFall; }
                else if (p != null && !G.InWater(p.pos.x, p.pos.y + p.size.y * 0.4f) && (huntLunge -= dt) <= 0f)
                {
                    // whoever keeps out of the water (on a ledge) is leapt at from the high water
                    huntLunge = huntLungeEvery;
                    float side = Random.value < 0.5f ? -1f : 1f;
                    launchX = Mathf.Clamp(p.pos.x + side * Random.Range(2.5f, 3.5f), 1.5f + Half, G.Width - 1.5f - Half);
                    if (!G.InWater(launchX, Surface - 0.5f)) launchX = PitX(p.pos.x);
                    state = State.Fin; timer = finTime * 0.8f;
                    Tell();
                    Sfx.Play("eel", pos, 0.7f, 1.2f);
                    G.SetPool(poolIdx, pl);
                    return;
                }
            }
            else
            {
                pl.level = Mathf.MoveTowards(pl.level, pl.low, (pl.high - pl.low) / surgeFall * dt);
                if (timer <= 0f) { pl.level = pl.low; surgeOn = false; state = State.Lurk; timer = Rest(actionGap); }
            }
            G.SetPool(poolIdx, pl);
            // it hunts whoever is in the water; the others it waits for below; as the water falls it goes back into its pit
            Vector2 to;
            if (state == State.SurgeFall) to = new Vector2((pitMin + pitMax + 1) * 0.5f, Pool.yMin + 1f);
            else if (p != null && G.InWater(p.pos.x, p.pos.y + p.size.y * 0.4f)) to = p.Center;
            else to = new Vector2(p != null ? PitX(p.pos.x) : pos.x, Pool.yMin + 0.6f);
            SwimTo(to, state == State.Hunt ? huntSpeed : lurkSpeed * 0.5f, dt);
            if (state != State.Hunt && pos.y > Pool.level - size.y - 0.15f) SinkTo(Pool.level - size.y - 0.15f, dt);
        }

        // ------------------------------------------------------------------ for the tests

        /// <summary>Starts a lunge at the player right now (tests).</summary>
        public void LungeNow() { var p = Target; if (p != null) Lunge(p); }
        /// <summary>Starts the shock right now (tests).</summary>
        public void ShockNow() { state = State.ShockTell; timer = shockTell; Tell(); }
        /// <summary>Starts the surge right now (tests).</summary>
        public void SurgeNow() { surgeOn = true; state = State.SurgeRise; timer = surgeRise; surgeTimer = surgeCooldown; }
        /// <summary>Stirs up the whirlpool right now (tests).</summary>
        public void WhirlNow() { var w = World.SpawnById(whirlId, new Vector2((pitMin + pitMax + 1) * 0.5f, Pool.yMin)) as Whirlpool; if (w != null) w.life = whirlLife; }

        public override bool TakeDamage(in DamageInfo d)
        {
            if (Hidden) return false;
            return base.TakeDamage(d);
        }

        protected override void OnGreedyStomp(PlayerController p, int away)
        {
            p.Shove(new Vector2(away * 9f, 10f), 0.35f);
            Fx.Splash(new Vector2(pos.x, pos.y + size.y), 8);
            Sfx.Play("eel", pos, 0.8f, 1.4f);
        }

        // ------------------------------------------------------------------ looks

        /// <summary>Where the body joins the head: the back of the head, turned the way the head is.</summary>
        Vector2 Neck()
        {
            float a = state == State.Leap ? Mathf.Atan2(vel.y, Mathf.Abs(vel.x)) * facing : 0f;
            var back = new Vector2(-facing * Mathf.Cos(a), -Mathf.Sin(a) * facing);
            return Center + back * (size.x * 0.4f);
        }

        /// <summary>
        /// The body is a chain: each ring is pulled to a fixed step behind the one before it (never closer, never
        /// further), so it never bunches up on itself however the head turns. Under water it sags a little; on rock
        /// it lies on the rock.
        /// </summary>
        void MoveBody(float dt)
        {
            if (seg == null) return;
            var g = G;
            Vector2 prev = Neck();
            float step = segmentGap * 0.8f;
            for (int i = 0; i < seg.Length; i++)
            {
                var s = seg[i];
                if (g.InWater(s.x, s.y)) s.y -= 0.6f * dt;
                var d = s - prev;
                float l = d.magnitude;
                s = l > 0.0001f ? prev + d / l * (i == 0 ? step : segmentGap) : prev + new Vector2(-facing * segmentGap, 0f);
                // never inside rock: on the rock it lies on top
                int cx = Mathf.FloorToInt(s.x), cy = Mathf.FloorToInt(s.y - 0.3f);
                if (g.IsSolid(cx, cy) && !g.IsSolid(cx, cy + 1)) s.y = cy + 1.3f;
                seg[i] = s;
                prev = s;
            }
        }

        /// <summary>In a leap the whole of it is out of the water and every ring of it hurts, not only the jaws.</summary>
        void BodyBites(PlayerController p)
        {
            if (p == null || p.IsDead || p.DashSafe || seg == null) return;
            var c = p.Center;
            for (int i = 0; i < seg.Length; i++)
            {
                float r = 0.42f * Mathf.Lerp(1f, 0.55f, i / (float)Mathf.Max(1, seg.Length - 1)) + 0.3f;
                if ((seg[i] - c).sqrMagnitude < r * r)
                {
                    int dir = p.pos.x < seg[i].x ? -1 : 1;
                    p.TakeDamage(new DamageInfo(bodyDamage, DamageType.Contact, this, new Vector2(dir * 6f, 6f), displayName));
                    return;
                }
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            if (headFrames != null && headFrames.Length >= 3)
            {
                var f = state == State.ShockTell || state == State.Shock ? headFrames[2] : state == State.Leap || state == State.SpoutTell || Attacking ? headFrames[1] : headFrames[0];
                if (sr.sprite != f) sr.sprite = f;
            }
            if (!Countering)
            {
                // the head turns along the way it moves (in the air)
                float a = state == State.Leap ? Mathf.Clamp(Mathf.Atan2(vel.y, Mathf.Abs(vel.x)) * Mathf.Rad2Deg * facing, -35f, 35f) : 0f;
                visAngle = Mathf.LerpAngle(visAngle, a, 1f - Mathf.Exp(-10f * Time.deltaTime));      // (it turns, it does not snap)
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, visAngle);
            }
            bool glow = state == State.ShockTell || state == State.Shock;
            Color tint = glow && (Time.time * 14f) % 2f < 1f ? new Color(0.7f, 0.95f, 1f) : Color.white;
            for (int i = 0; i < parts.Count && seg != null && i < seg.Length; i++)
            {
                var r = parts[i];
                if (r == null) continue;
                Vector2 ahead = i == 0 ? Neck() : seg[i - 1];
                var dir = ahead - seg[i];                    // the way this ring faces: towards the head
                r.transform.position = seg[i];
                r.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                r.flipY = dir.x < 0f;                         // (its back stays up)
                r.color = tint;
                r.enabled = !Dead;
            }
            if (fin != null) fin.enabled = false;           // (the anglerfish shows its own lantern: no second one)
            // its light sits in its lantern and goes where the lantern goes
            if (lanternLight == null) lanternLight = transform.Find("GlowLight");
            if (lanternLight != null) lanternLight.position = LanternAt();
        }

        Transform lanternLight;
        float visAngle;

        /// <summary>Where its lantern is (the bulb on the stalk over its brow), turned with it.</summary>
        Vector2 LanternAt()
        {
            float a = Countering ? 0f : visAngle;
            var o = (Vector2)(Quaternion.Euler(0f, 0f, a) * new Vector3(facing * 1.31f, 2.19f, 0f));
            return pos + o;
        }
    }
}
