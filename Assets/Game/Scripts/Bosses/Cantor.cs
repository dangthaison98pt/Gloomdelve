using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Geode's second boss (fought when the geode comes third or fourth in a run - the Facet rules it earlier):
    /// the Cantor, a hunched colossus of dark geode rock grown over with amethyst, with a hollow of crystal in its
    /// chest, that sings. A fight about the crystals of the geode (ResonantCrystal): it grows them, it throws them, it
    /// sets them off - and their shards cut it as gladly as the player. It walks the floor and keeps close. Its moves
    /// come in random order (never the same twice running), none shared with the other bosses, and it picks them by
    /// where the player stands - nobody is left alone for long:
    ///  - Hurl: it breaks a chunk of amethyst off its back and throws it at the player. Where the chunk lands - if it
    ///    misses - it stands as a new crystal. Keep moving. (Raging, a second chunk follows at where the player went.)
    ///  - Sow: it stamps and crystals grow out of the floor close about the player (never right under them).
    ///  - Song (only when a crystal stands near the player): its chest opens and it gathers its voice (the warning:
    ///    the hollow glows, rings spread from it), then it sings: every whole crystal in the hall rings - and a moment
    ///    later bursts, shards to both sides and up at a slant. Get clear of the crystals (or ring one beside it first:
    ///    the shards cut it too). While it sings it stands rooted with its chest open: every blow counts double. Then it
    ///    stands spent for a moment.
    ///  - Topple (only when the player is near in front of it): it leans back (the warning) and falls flat on its
    ///    face, crushing whatever lies before it. Step back, or slip round behind it. It lies there a while before it
    ///    pushes itself up: the opening. Its fall sets any crystal under it ringing.
    /// At half health it rages: shorter rests, more crystals, two chunks to a hurl, and its fall sends a wave along
    /// the floor to each side (jump it). Stomped too often it shrugs the player off.
    /// </summary>
    public class Cantor : Boss
    {
        [Tooltip("Pictures: 0-1 walking, 2 fist raised, 3 stamping, 4 singing (chest open), 5 leaning back (about to fall), 6 spent, 7 lying on its face, 8 throwing.")]
        public Sprite[] frames;
        public float restTime = 0.9f;
        public float tellTime = 0.45f;
        public float walkSpeed = 2.6f;
        public float keepDistance = 3.2f;
        [Header("Hurl")]
        public string gemId = "cantorgem";
        public float hurlTell = 0.5f;
        public float hurlFlight = 0.75f;
        [Tooltip("Raging: the second chunk follows this long after the first.")] public float secondHurl = 0.4f;
        [Header("Sow")]
        public string crystalId = "crystal";
        public int sow = 2;
        public int sowRaging = 3;
        [Tooltip("With this many whole crystals about it does not grow more.")] public int maxCrystals = 5;
        [Tooltip("A new crystal grows no nearer the player than this.")] public float sowClear = 2f;
        [Header("Song")]
        [Tooltip("It sings only when a whole crystal stands this near the player.")] public float songNear = 4.5f;
        [Tooltip("Gathering its voice: the warning.")] public float songTell = 0.7f;
        [Tooltip("It sings this long, rooted, chest open (blows count double).")] public float songTime = 1.1f;
        public float spentTime = 0.9f;
        [Header("Topple")]
        [Tooltip("It topples only when the player is this near in front of it (tiles from its middle).")] public float toppleRange = 4f;
        public float toppleTell = 0.6f;
        [Tooltip("How far in front of its front edge its fall crushes.")] public float toppleReach = 3f;
        [Tooltip("Lying on its face: the opening.")] public float downTime = 1.5f;
        public float riseTime = 0.35f;
        public float shockSpeed = 9f;
        [Header("Rage")]
        [Range(0, 1)] public float rageAt = 0.5f;
        public float rageRest = 0.75f;

        static readonly Color AmethystC = new Color(0.82f, 0.55f, 1f);
        enum State { Idle, Tell, Stamp, Gather, Sing, Spent, Lean, Down, Rise, Throw }
        enum Move { Sow, Song, Topple, Hurl }
        State state;
        Move pending;
        float timer, walkClock, ringFx, secondT;
        bool raging, secondDone;

        [System.NonSerialized] public bool holdMoves;
        /// <summary>Times its fall crushed the player (tests).</summary>
        [System.NonSerialized] public int hitsOnPlayer;
        /// <summary>Moves it has started (tests).</summary>
        [System.NonSerialized] public int movesStarted;
        public bool Telling => state == State.Tell || state == State.Gather || state == State.Lean;
        public bool Singing => state == State.Sing;
        public bool Spent => state == State.Spent;
        public bool Down => state == State.Down;
        public bool Throwing => state == State.Throw;
        public bool Raging => raging;
        public bool Busy => state != State.Idle;
        public float TimeLeft => timer;
        public string StateName => state.ToString();
        /// <summary>Where its fall crushes (tests).</summary>
        public Rect ToppleRect => facing > 0
            ? new Rect(pos.x, pos.y, size.x * 0.5f + toppleReach, 2.2f)
            : new Rect(pos.x - size.x * 0.5f - toppleReach, pos.y, size.x * 0.5f + toppleReach, 2.2f);

        public override bool Attacking => false;

        public override void OnSpawn()
        {
            base.OnSpawn();
            state = State.Idle; timer = 1.2f; raging = false;
        }

        public void SowNow() => Begin(Move.Sow);
        public void SongNow() => Begin(Move.Song);
        public void ToppleNow() => Begin(Move.Topple);
        public void HurlNow() => Begin(Move.Hurl);

        /// <summary>Whole crystals in the hall.</summary>
        int WholeCrystals()
        {
            int n = 0;
            foreach (var e in World.Entities) if (e is ResonantCrystal c && !c.Dead && c.Whole) n++;
            return n;
        }

        /// <summary>A whole crystal stands within 'songNear' of the player: a song would reach them.</summary>
        bool CrystalNear(PlayerController p)
        {
            if (p == null) return false;
            foreach (var e in World.Entities)
                if (e is ResonantCrystal c && !c.Dead && c.Whole && Mathf.Abs(c.pos.x - p.pos.x) < songNear && Mathf.Abs(c.pos.y - p.pos.y) < 3f) return true;
            return false;
        }

        /// <summary>While it sings its chest lies open: the player's blows count double.</summary>
        public override bool TakeDamage(in DamageInfo d)
        {
            bool player = d.type == DamageType.Whip || d.type == DamageType.Stomp || d.type == DamageType.Thrown;
            if (state == State.Sing && player)
                return base.TakeDamage(new DamageInfo(d.amount * 2, d.type, d.source, d.knockback, d.cause));
            return base.TakeDamage(d);
        }

        bool PlayerInFront(PlayerController p) =>
            p != null && Mathf.Abs(p.pos.y - pos.y) < 2f && (p.pos.x - pos.x) * facing > 0f && Mathf.Abs(p.pos.x - pos.x) < toppleRange;

        void Begin(Move m)
        {
            var p = Target;
            if (p != null && Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1;
            if (m == Move.Song && WholeCrystals() == 0) m = Move.Hurl;
            if (m == Move.Sow && WholeCrystals() >= maxCrystals) m = Move.Hurl;
            pending = m;
            movesStarted++;
            switch (m)
            {
                case Move.Song:
                    state = State.Gather; timer = songTell; ringFx = 0f;
                    Sfx.Play("crystal_hum", pos, 1f, 0.5f);
                    break;
                case Move.Topple:
                    state = State.Lean; timer = toppleTell;
                    Sfx.Play("crystal_groan", pos, 0.9f, 0.55f);
                    break;
                case Move.Hurl:
                    state = State.Tell; timer = hurlTell;
                    Sfx.Play("shatter", pos, 0.6f, 0.6f);
                    Fx.Debris(new Vector2(pos.x - facing * 0.6f, pos.y + size.y), AmethystC, 4);
                    break;
                default:
                    state = State.Tell; timer = tellTime;
                    Sfx.Play("crystal_groan", pos, 0.8f, 0.7f);
                    break;
            }
            Tell();
        }

        /// <summary>What to do next, by where the player stands: close in front - the fall (every other time); a
        /// crystal by them - mostly the song; otherwise mostly a hurl, now and then sowing.</summary>
        void Choose(PlayerController p)
        {
            // (one list of moves for the bag: drawing from lists of different lengths would hand out numbers one of them lacks)
            if (PlayerInFront(p) && Random.value < 0.5f) { Begin(Move.Topple); return; }
            int k = NextMove(0, 0, 1, 1, 2);
            Move m = k <= 1 ? Move.Song : k <= 3 ? Move.Hurl : Move.Sow;
            if (m == Move.Song && !CrystalNear(p)) m = Move.Hurl;
            Begin(m);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (HoldCounterPose(dt)) return;
            var p = Target;
            timer -= dt;
            if (!raging && HealthFraction <= rageAt && (state == State.Idle || state == State.Spent || state == State.Down))
            {
                raging = true;
                restScale *= rageRest;
                Fx.Shake(0.35f);
                Fx.Sparks(new Vector2(pos.x, pos.y + size.y * 0.6f), AmethystC, 18, 6f);
                Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.6f), "!!", AmethystC, 0.8f);
                Sfx.Play("crystal_hum", pos, 1f, 0.4f);
            }
            switch (state)
            {
                case State.Idle:
                {
                    float want = 0f;
                    if (p != null)
                    {
                        float dx = p.pos.x - pos.x;
                        if (Mathf.Abs(dx) > 0.4f) facing = dx > 0f ? 1 : -1;
                        if (Mathf.Abs(dx) > keepDistance && !WallAhead(facing, 0.1f)) want = facing * walkSpeed;
                    }
                    vel.x = Mathf.MoveTowards(vel.x, want, 24f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f && p != null && grounded && !holdMoves) Choose(p);
                    break;
                }
                case State.Tell:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (p != null && pending == Move.Hurl && Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1;
                    if (timer <= 0f)
                    {
                        if (pending == Move.Hurl) { HurlGem(p); state = State.Throw; timer = raging ? secondHurl + 0.45f : 0.45f; secondDone = !raging; secondT = secondHurl; }
                        else { SowCrystals(p); state = State.Stamp; timer = 0.45f; }
                    }
                    break;
                case State.Throw:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (!secondDone) { secondT -= dt; if (secondT <= 0f) { secondDone = true; if (p != null) facing = p.pos.x > pos.x ? 1 : -1; HurlGem(p); } }
                    if (timer <= 0f) { state = State.Idle; timer = Rest(restTime); }
                    break;
                case State.Gather:
                {
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    ringFx -= dt;
                    float k = 1f - Mathf.Clamp01(timer / songTell);
                    if (ringFx <= 0f) { ringFx = 0.15f; VoiceRing(new Vector2(pos.x, pos.y + size.y * 0.55f), AmethystC, 0.5f + k * 1.5f); }
                    if (timer <= 0f) Sing();
                    break;
                }
                case State.Sing:
                    vel.x = 0f;
                    StepPhysics(dt, gravity);
                    ringFx -= dt;
                    if (ringFx <= 0f) { ringFx = 0.12f; VoiceRing(new Vector2(pos.x, pos.y + size.y * 0.55f), AmethystC, 2.5f + Random.Range(0f, 2f)); }
                    if (timer <= 0f) { state = State.Spent; timer = spentTime; }
                    break;
                case State.Lean:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) Fall(p);
                    break;
                case State.Down:
                    vel.x = 0f;
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) { state = State.Rise; timer = riseTime; Fx.Dust(pos, 6); Sfx.Play("crystal_groan", pos, 0.7f, 0.6f); }
                    break;
                case State.Rise:
                case State.Stamp:
                case State.Spent:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) { state = State.Idle; timer = Rest(restTime); }
                    break;
            }
        }

        /// <summary>A ring of its voice going out from the hollow in its chest: motes of light on a circle.</summary>
        static void VoiceRing(Vector2 c, Color col, float r)
        {
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                Fx.Motes(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, col, 1, 0.05f, 0.05f);
            }
        }

        // ---- the hurl

        void HurlGem(PlayerController p)
        {
            Vector2 from = new Vector2(pos.x - facing * 0.3f, pos.y + size.y + 0.2f);
            float tx = p != null ? p.pos.x : pos.x + facing * 4f;
            var g = World.Grid;
            tx = Mathf.Clamp(tx, 1.5f, g.Width - 1.5f);
            var s = FireShot(from, Vector2.zero, gemId);
            if (s == null) return;
            s.vel = Lob(from, new Vector2(tx, pos.y + 0.2f), s.fall > 0f ? s.fall : 30f, hurlFlight);
            Fx.Debris(from, AmethystC, 6);
            Sfx.Play("throw", pos, 1f, 0.5f);
        }

        // ---- sowing

        /// <summary>Spots on open floor close about the player where a crystal may grow: not under the player, not
        /// under it, not on another crystal.</summary>
        List<float> SowSpots(PlayerController p, int n)
        {
            var g = World.Grid;
            var spots = new List<float>();
            var taken = new List<float>();
            foreach (var e in World.Entities) if (e is ResonantCrystal c && !c.Dead) taken.Add(c.pos.x);
            float px = p != null ? p.pos.x : pos.x;
            int fy = Mathf.RoundToInt(pos.y);
            foreach (float d in new[] { 2.5f, -2.5f, 4f, -4f, 3f, -3f, 5.5f, -5.5f, 7f, -7f })
            {
                if (spots.Count >= n) break;
                float x = Mathf.Floor(px + d) + 0.5f;
                int cx = Mathf.FloorToInt(x);
                if (!g.IsEmpty(cx, fy) || !g.IsSolid(cx, fy - 1)) continue;
                if (Mathf.Abs(x - px) < sowClear || Mathf.Abs(x - pos.x) < size.x * 0.5f + 0.4f) continue;
                bool near = false;
                foreach (float t in taken) if (Mathf.Abs(t - x) < 1.2f) near = true;
                foreach (float t in spots) if (Mathf.Abs(t - x) < 1.2f) near = true;
                if (near) continue;
                spots.Add(x);
            }
            return spots;
        }

        void SowCrystals(PlayerController p)
        {
            Fx.Shake(0.35f);
            Fx.Dust(new Vector2(pos.x + facing * 0.8f, pos.y), 8);
            Sfx.Play("thud", pos, 1f, 0.6f);
            int n = Mathf.Min(raging ? sowRaging : sow, Mathf.Max(0, maxCrystals - WholeCrystals()));
            int fy = Mathf.RoundToInt(pos.y);
            foreach (float x in SowSpots(p, n))
            {
                World.SpawnById(crystalId, new Vector2(x, fy));
                Fx.Debris(new Vector2(x, fy + 0.3f), AmethystC, 8);
                Fx.Sparks(new Vector2(x, fy + 0.5f), AmethystC, 6, 3f);
            }
            Sfx.Play("crystal_ring", pos, 0.8f, 0.9f);
        }

        // ---- the song

        void Sing()
        {
            state = State.Sing; timer = songTime; ringFx = 0f;
            foreach (var e in World.Entities)
                if (e is ResonantCrystal c && !c.Dead && c.Whole) c.Ring();
            Fx.Shake(0.3f);
            Sfx.Play("crystal_ring", pos, 1f, 0.35f);
            LevelLighting.Flash(new Vector2(pos.x, pos.y + size.y * 0.55f), AmethystC, 5f, 0.6f, 0.3f);
        }

        // ---- the fall

        void Fall(PlayerController p)
        {
            var rect = ToppleRect;
            state = State.Down; timer = downTime;
            Fx.Shake(0.55f);
            Vector2 at = new Vector2(pos.x + facing * (size.x * 0.5f + toppleReach * 0.5f), pos.y);
            Fx.Dust(at, 12);
            Fx.Debris(at + Vector2.up * 0.3f, new Color(0.42f, 0.34f, 0.3f), 10);
            Sfx.Play("thud", pos, 1f, 0.45f);
            if (p != null && !p.IsDead && rect.Overlaps(p.Bounds))
            {
                hitsOnPlayer++;
                p.TakeDamage(new DamageInfo(contactDamage, DamageType.Crush, this, new Vector2(facing * 7f, 6f), displayName));
            }
            // a crystal it falls on rings
            foreach (var e in World.Entities)
                if (e is ResonantCrystal c && !c.Dead && c.Whole && rect.Overlaps(c.Bounds)) c.Ring();
            if (raging) Shockwave(shockSpeed, AmethystC);
            // it lies where it fell: its middle comes forward (not through a wall), so a blow on the body lying there lands
            var g = World.Grid;
            float shift = 0f;
            for (float s = 0.1f; s <= 1.3f; s += 0.1f)
            {
                float edge = pos.x + facing * (size.x * 0.5f + s);
                if (g.IsSolid(Mathf.FloorToInt(edge), Mathf.FloorToInt(pos.y + 0.2f))) break;
                shift = s;
            }
            pos.x += facing * shift; prevPos = pos;
        }

        /// <summary>Stomped again and again: it shrugs the player off its crystal back - it cuts.</summary>
        protected override void OnGreedyStomp(PlayerController p, int away)
        {
            var throwOff = new Vector2(away * 7f, 10f);
            if (!p.TakeDamage(new DamageInfo(1, DamageType.Contact, this, throwOff, displayName + "'s crystals")))
                p.Shove(throwOff, 0.2f);
            Fx.Debris(new Vector2(pos.x, pos.y + size.y), AmethystC, 10);
            Fx.Shake(0.3f);
            Sfx.Play("shatter", pos, 1f, 1f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 9) return;
            int f;
            switch (state)
            {
                case State.Tell: f = 2; break;
                case State.Throw: f = 8; break;
                case State.Stamp: f = 3; break;
                case State.Gather: case State.Sing: f = 4; break;
                case State.Lean: f = 5; break;
                case State.Down: f = 7; break;
                case State.Rise: case State.Spent: f = 6; break;
                default:
                    if (Mathf.Abs(vel.x) > 0.3f) { walkClock += Time.deltaTime * Mathf.Abs(vel.x) * 1.6f; f = (int)walkClock % 2; }
                    else f = 0;
                    break;
            }
            if (Countering) f = 5;
            sr.sprite = frames[f];
            if (raging && sr.color.g > 0.5f) sr.color = new Color(1f, 0.88f, 1f, sr.color.a);
        }
    }
}
