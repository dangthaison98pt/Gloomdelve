using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Gearworks' second boss (fought when the machine hall comes third or fourth in a run - the Cogwyrm rules it
    /// earlier): the Foreman, an iron overseer with a furnace in its chest, a great magnet on it, a hammer for an
    /// arm and the lever of the hall on its back. It walks the floor (it can always be reached) - the belts of the
    /// hall carry it as they carry the player. Its moves come in random order (never the same twice running), none
    /// shared with the other bosses:
    ///  - Press line (twice as often): it reaches back and pulls its lever. The belts stop, and a row of stamping
    ///    presses (Press) appears under the ceiling, a column every few tiles over the whole hall but around it -
    ///    they rattle (the warning), then come down one after another. Stand between them (or right beside it).
    ///    Then the belts start again - the other way - and it stands letting off steam: the opening.
    ///  - Magnet: the magnet on its chest glows and hums, and pulls the player towards it for a moment (heavy boots
    ///    halve the pull); then it brings its hammer down in front of it. Run away against the pull (with the belts
    ///    running towards it as well the player is still faster), or slip past it to its back. The hammer sticks in
    ///    the floor: the second opening.
    ///  - Gears: it hurls a volley of gears in arcs, on the player and to either side. Each bursts where it lands.
    /// At half health it rages: shorter rests, a second row of presses between the first, more gears, and its
    /// hammer sends a wave along the floor to each side (jump it). Only its presses, hammer, gears and waves hurt.
    /// Stomped too often it vents steam on whoever stands on it.
    /// </summary>
    public class Foreman : Boss
    {
        [Tooltip("Pictures: 0-1 walking, 2 pulling the lever, 3 magnet glowing (pulling), 4 hammer raised, 5 hammer in the floor (stuck), 6 venting steam.")]
        public Sprite[] frames;
        public float restTime = 1.2f;
        public float tellTime = 0.6f;
        public float walkSpeed = 2.2f;
        [Tooltip("It walks up to the player until they are this near, then holds there.")] public float keepDistance = 4f;
        [Header("Press line")]
        public string pressId = "press";
        [Tooltip("Tiles between two columns of presses.")] public float pressSpacing = 3f;
        [Tooltip("No press comes down this near its own middle.")] public float pressClear = 2.2f;
        [Tooltip("Between one press of the row coming down and the next.")] public float pressStagger = 0.08f;
        [Tooltip("Raging: the second row (between the columns of the first) starts this long after the first.")] public float secondRowDelay = 1.4f;
        [Tooltip("Letting off steam after a press line: the opening.")] public float ventTime = 1.4f;
        [Header("Magnet")]
        public float magnetTell = 0.5f;
        [Tooltip("How fast the magnet pulls the player towards it (tiles/s; the player runs at 6.4, a belt carries at 3).")] public float magnetPull = 2.5f;
        public float magnetTime = 1.3f;
        public float hammerTell = 0.35f;
        [Tooltip("How far in front of its front edge the hammer comes down.")] public float hammerReach = 2.4f;
        [Tooltip("Hammer in the floor: the opening.")] public float stuckTime = 1.6f;
        public float shockSpeed = 9f;
        [Header("Gears")]
        public string gearId = "gearshot";
        public int gears = 3;
        public int gearsRaging = 5;
        public float gearInterval = 0.18f;
        public float gearFlight = 0.85f;
        public float gearSpacing = 2.6f;
        [Header("Rage")]
        [Range(0, 1)] public float rageAt = 0.5f;
        public float rageRest = 0.75f;

        static readonly Color SteamC = new Color(0.92f, 0.92f, 0.95f);
        static readonly Color FurnaceC = new Color(1f, 0.6f, 0.25f);
        enum State { Idle, Tell, Presses, Vent, Magnet, HammerTell, Stuck, Throw }
        enum Move { Presses, Magnet, Gears }
        State state;
        Move pending;
        float timer, walkClock, throwT, secondRowT;
        int gearsLeft;
        bool raging, secondRowDone;

        [System.NonSerialized] public bool holdMoves;
        /// <summary>Times its hammer caught the player (tests).</summary>
        [System.NonSerialized] public int hitsOnPlayer;
        public bool Telling => state == State.Tell || state == State.HammerTell;
        public bool Pulling => state == State.Magnet;
        public bool Stuck => state == State.Stuck;
        public bool Venting => state == State.Vent;
        public bool Raging => raging;
        public bool Busy => state != State.Idle;
        public float TimeLeft => timer;
        public string StateName => state.ToString();
        /// <summary>Where its hammer comes down (tests).</summary>
        public Rect HammerRect => facing > 0
            ? new Rect(pos.x + size.x * 0.25f, pos.y, size.x * 0.25f + hammerReach, 2.2f)
            : new Rect(pos.x - size.x * 0.5f - hammerReach, pos.y, size.x * 0.25f + hammerReach, 2.2f);

        /// <summary>Touching it never hurts: its hammer, presses and gears do.</summary>
        public override bool Attacking => false;

        public override void OnSpawn()
        {
            base.OnSpawn();
            state = State.Idle; timer = 1.5f; raging = false;
        }

        public void PressesNow() => Begin(Move.Presses);
        public void MagnetNow() => Begin(Move.Magnet);
        public void GearsNow() => Begin(Move.Gears);

        void Begin(Move m)
        {
            var p = Target;
            if (p != null && Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1;
            pending = m;
            state = State.Tell; timer = m == Move.Magnet ? magnetTell : tellTime;
            Tell();
            if (m == Move.Presses) Sfx.Play("switch", pos, 1f, 0.6f);
            else if (m == Move.Magnet) Sfx.Play("zap", pos, 0.6f, 0.4f);
            else Sfx.Play("steam_horn", pos, 0.8f, 1.2f);
            if (m == Move.Presses) SetBelts(stop: true);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (HoldCounterPose(dt)) return;
            var p = Target;
            timer -= dt;
            if (!raging && HealthFraction <= rageAt && (state == State.Idle || state == State.Stuck || state == State.Vent))
            {
                raging = true;
                restScale *= rageRest;
                Fx.Shake(0.35f);
                Fx.Sparks(new Vector2(pos.x, pos.y + size.y * 0.6f), FurnaceC, 16, 6f);
                Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.6f), "!!", FurnaceC, 0.8f);
                Sfx.Play("steam_horn", pos, 1f, 0.5f);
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
                    vel.x = Mathf.MoveTowards(vel.x, want, 20f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f && p != null && grounded && !holdMoves)
                    {
                        // presses (twice as often), the magnet, gears
                        int k = NextMove(0, 0, 1, 2);
                        Begin(k <= 1 ? Move.Presses : k == 2 ? Move.Magnet : Move.Gears);
                    }
                    break;
                }
                case State.Tell:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (pending == Move.Magnet && World.Frame % 3 == 0) Fx.Sparks(new Vector2(pos.x + facing * 0.7f, pos.y + size.y * 0.55f), new Color(0.6f, 0.8f, 1f), 1, 2f);
                    if (timer <= 0f) Act(p);
                    break;
                case State.Presses:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (raging && !secondRowDone)
                    {
                        secondRowT -= dt;
                        if (secondRowT <= 0f) { secondRowDone = true; PressRow(pressSpacing * 0.5f); timer = Mathf.Max(timer, PressRowTime() + 0.1f); }
                    }
                    if (timer <= 0f)
                    {
                        // the presses are up again: the belts start - the other way - and it lets off steam
                        SetBelts(stop: false, reverse: true);
                        state = State.Vent; timer = ventTime;
                        Sfx.Play("steam_vent", pos, 0.6f, 0.4f);
                    }
                    break;
                case State.Vent:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (World.Frame % 4 == 0) Fx.Dust(new Vector2(pos.x - facing * 0.6f, pos.y + size.y), 1);
                    if (timer <= 0f) { state = State.Idle; timer = Rest(restTime); }
                    break;
                case State.Magnet:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (p != null && !p.IsDead && Mathf.Abs(p.pos.y - pos.y) < 4f)
                    {
                        float d = pos.x - p.pos.x;
                        if (Mathf.Abs(d) > size.x * 0.5f + 0.3f)
                        {
                            var run = RunSession.Current;
                            float pull = magnetPull * (run != null && run.stats.beltGrip > 0f ? 0.5f : 1f);
                            p.Push(Mathf.Sign(d) * pull * dt);
                        }
                    }
                    if (World.Frame % 2 == 0) Fx.Sparks(new Vector2(pos.x + facing * 0.7f, pos.y + size.y * 0.55f), new Color(0.6f, 0.8f, 1f), 1, 3f);
                    if (timer <= 0f) { state = State.HammerTell; timer = hammerTell; Sfx.Play("steam_horn", pos, 0.9f, 0.7f); }
                    break;
                case State.HammerTell:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) Hammer(p);
                    break;
                case State.Stuck:
                    vel.x = 0f;
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) { state = State.Idle; timer = Rest(restTime); }
                    break;
                case State.Throw:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    throwT -= dt;
                    if (gearsLeft > 0 && throwT <= 0f && p != null)
                    {
                        ThrowGear(p, (raging ? gearsRaging : gears) - gearsLeft);
                        gearsLeft--; throwT = gearInterval;
                    }
                    if (gearsLeft <= 0 && timer <= 0f) { state = State.Idle; timer = Rest(restTime); }
                    break;
            }
        }

        void Act(PlayerController p)
        {
            switch (pending)
            {
                case Move.Presses:
                    state = State.Presses;
                    PressRow(0f);
                    timer = PressRowTime();
                    secondRowDone = false; secondRowT = secondRowDelay;
                    break;
                case Move.Magnet:
                    state = State.Magnet; timer = magnetTime;
                    Sfx.Play("zap", pos, 0.8f, 0.3f);
                    break;
                case Move.Gears:
                    state = State.Throw; gearsLeft = raging ? gearsRaging : gears; throwT = 0.05f;
                    timer = gearsLeft * gearInterval + 0.5f;
                    break;
            }
        }

        // ---- presses

        /// <summary>The columns of a row of presses: every pressSpacing tiles over the floor, none near its middle.</summary>
        public List<float> PressColumns(float offset)
        {
            var cols = new List<float>();
            var g = World.Grid;
            for (float x = 2.5f + offset; x < g.Width - 1.5f; x += pressSpacing)
            {
                if (Mathf.Abs(x - pos.x) < pressClear) continue;
                int cx = Mathf.FloorToInt(x), fy = Mathf.RoundToInt(pos.y);
                if (g.IsSolid(cx, fy) || !g.IsSolid(cx, fy - 1)) continue;          // (only over open floor)
                cols.Add(x);
            }
            return cols;
        }

        /// <summary>How long a whole row takes, from the first rattle to the last press back up.</summary>
        float PressRowTime()
        {
            int n = Mathf.Max(1, PressColumns(0f).Count);
            return 0.6f + n * pressStagger + 1.4f;
        }

        void PressRow(float offset)
        {
            var g = World.Grid;
            float floor = Mathf.Round(pos.y);
            int i = 0;
            foreach (float x in PressColumns(offset))
            {
                int cx = Mathf.FloorToInt(x), y = Mathf.RoundToInt(floor);
                while (y < g.Height - 1 && !g.IsSolid(cx, y + 1)) y++;           // up to the ceiling
                var e = World.SpawnById(pressId, new Vector2(x, y)) as Press;
                if (e == null) continue;
                e.pos = new Vector2(x, y + 1f - e.size.y); e.prevPos = e.pos;
                e.Arm(floor, i * pressStagger);
                i++;
            }
        }

        void SetBelts(bool stop, bool reverse = false)
        {
            foreach (var e in World.Entities)
                if (e is Conveyor c && !c.Dead)
                {
                    c.stopped = stop;
                    if (reverse) c.Reverse();
                }
        }

        // ---- hammer

        void Hammer(PlayerController p)
        {
            state = State.Stuck; timer = stuckTime;
            Fx.Shake(0.5f);
            Vector2 at = new Vector2(pos.x + facing * (size.x * 0.5f + hammerReach * 0.6f), pos.y);
            Fx.Dust(at, 10);
            Fx.Sparks(at + Vector2.up * 0.3f, FurnaceC, 8, 5f);
            Sfx.Play("thud", pos, 1f, 0.5f);
            if (p != null && !p.IsDead && HammerRect.Overlaps(p.Bounds))
            {
                hitsOnPlayer++;
                p.TakeDamage(new DamageInfo(contactDamage, DamageType.Crush, this, new Vector2(facing * 7f, 7f), displayName + "'s hammer"));
            }
            if (raging) Shockwave(shockSpeed, FurnaceC);
            Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.4f), "STUCK", new Color(1f, 0.85f, 0.5f), stuckTime * 0.8f);
        }

        // ---- gears

        void ThrowGear(PlayerController p, int index)
        {
            int pair = (index + 1) / 2;
            float side = index == 0 ? 0f : (index % 2 == 1 ? -1f : 1f);
            var g = World.Grid;
            float tx = Mathf.Clamp(p.pos.x + side * pair * gearSpacing, 1.5f, g.Width - 1.5f);
            Vector2 from = new Vector2(pos.x + facing * 0.9f, pos.y + size.y + 0.2f);
            var s = FireShot(from, Vector2.zero, gearId);
            if (s == null) return;
            s.vel = Lob(from, new Vector2(tx, pos.y + 0.2f), s.fall > 0f ? s.fall : 30f, gearFlight);
            Sfx.Play("throw", pos, 0.9f, 0.7f);
        }

        /// <summary>Dead (or gone) with its lever pulled: the belts run again.</summary>
        protected override void Die(in DamageInfo d)
        {
            if (World != null) SetBelts(stop: false);
            base.Die(d);
        }

        /// <summary>Stomped again and again: it vents steam on whoever stands on it - it scalds.</summary>
        protected override void OnGreedyStomp(PlayerController p, int away)
        {
            var throwOff = new Vector2(away * 7f, 11f);
            if (!p.TakeDamage(new DamageInfo(1, DamageType.Fire, this, throwOff, displayName + "'s steam")))
                p.Shove(throwOff, 0.2f);
            Fx.Dust(new Vector2(pos.x, pos.y + size.y), 8);
            Fx.Shake(0.3f);
            Sfx.Play("steam_vent", pos, 1f, 0.5f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 7) return;
            int f;
            switch (state)
            {
                case State.Tell: f = pending == Move.Presses ? 2 : pending == Move.Magnet ? 3 : 4; break;
                case State.Presses: f = 2; break;
                case State.Magnet: f = 3; break;
                case State.HammerTell: f = 4; break;
                case State.Stuck: f = 5; break;
                case State.Vent: f = 6; break;
                case State.Throw: f = 4; break;
                default:
                    if (Mathf.Abs(vel.x) > 0.3f) { walkClock += Time.deltaTime * Mathf.Abs(vel.x) * 1.4f; f = (int)walkClock % 2; }
                    else f = 0;
                    break;
            }
            if (Countering) f = 6;
            sr.sprite = frames[f];
            if (raging && sr.color.g > 0.5f) sr.color = new Color(1f, 0.85f, 0.75f, sr.color.a);
        }
    }
}
