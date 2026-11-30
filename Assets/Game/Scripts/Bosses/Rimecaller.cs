using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Frostdeep's second boss (fought when the hollows come third or fourth in a run - the Yeti King rules them
    /// earlier): the Rimecaller, a witch of ice who floats over the frozen floor. A fight about the floor under the
    /// player's feet. She drifts a few steps to one side of the player, just high enough that a jump and a stroke
    /// reach her, and works through her moves in random order (never the same twice running), none shared with the
    /// other bosses:
    ///  - Spikes (twice as often): she points at the floor and a row of ice spikes bursts up out of it, one after
    ///    another, running from under her towards the player and on past them. Frost glitters where each will come:
    ///    jump between them, or over them. Each one hurts and freezes (a fur coat only slows).
    ///  - Orb: she raises a ball of ice over her head and hurls it at the player in an arc; wherever it breaks it
    ///    bursts into shards that fly out all round. The blade cuts it down whole, before it breaks.
    ///  - Plunge: she rises over the player, hangs there a moment (the warning) and drops like a hailstone. The
    ///    landing sends a wave of ice along the floor to each side - and leaves her kneeling, spent, on the floor:
    ///    the opening of the fight.
    /// At half health the cold gets into her voice: shorter rests, her spikes run from both sides of the hall at
    /// once, and she plunges twice. Touching her is harmless but for the plunge. Stomped too often she freezes the
    /// player where they stand and throws them off.
    /// </summary>
    public class Rimecaller : Boss
    {
        [Tooltip("Pictures: 0-1 floating, 2 pointing down (spikes), 3 arms up (the orb), 4 plunging, 5 kneeling (spent).")]
        public Sprite[] frames;
        public float restTime = 1.15f;
        public float tellTime = 0.55f;
        [Header("Hover")]
        [Tooltip("How high she floats over the floor (the bottom of her robe): low enough for a jump and a stroke to reach.")] public float hoverHeight = 2.1f;
        [Tooltip("She keeps this far to one side of the player.")] public float sideOffset = 3f;
        public float driftSpeed = 3.5f;
        [Header("Spikes")]
        public string spikeId = "icespike";
        public float spikeStep = 1.25f;
        public float spikeDelay = 0.12f;
        public int spikesMax = 16;
        [Header("Orb")]
        public string orbId = "iceorb";
        public float orbFlight = 0.9f;
        [Header("Plunge")]
        public float plungeRise = 0.9f;
        public float plungeHang = 0.5f;
        public float plungeSpeed = 24f;
        public float shockSpeed = 8.5f;
        [Tooltip("Kneeling on the floor after a plunge: the opening.")] public float spentTime = 1.8f;
        public float freezeOnStomp = 1f;
        [Header("Rage")]
        [Range(0, 1)] public float rageAt = 0.5f;
        public float rageRest = 0.75f;

        static readonly Color Frost = new Color(0.75f, 0.92f, 1f);
        enum State { Hover, Tell, Orb, Rise, Hang, Plunge, Spent, Rest }
        enum Move { Spikes, Orb, Plunge }
        State state;
        Move pending;
        float timer, floorY, bob;
        int repeats;
        bool raging, plungeHurt;

        [System.NonSerialized] public bool holdMoves;
        public bool Telling => state == State.Tell;
        public bool Plunging => state == State.Plunge;
        public bool Hanging => state == State.Hang;
        public bool Spent => state == State.Spent;
        public bool Raging => raging;
        public bool Busy => state != State.Hover;
        public float FloorY => floorY;

        /// <summary>Only the plunge hurts.</summary>
        public override bool Attacking => state == State.Plunge;
        public override bool TriggersTraps => state == State.Plunge || state == State.Spent;

        public override void OnSpawn()
        {
            base.OnSpawn();
            floorY = pos.y;
            pos.y = floorY + hoverHeight;
            prevPos = pos;
            state = State.Hover; timer = 1.6f;
        }

        public void SpikesNow() => Begin(Move.Spikes);
        public void OrbNow() => Begin(Move.Orb);
        public void PlungeNow() => Begin(Move.Plunge);

        void Begin(Move m)
        {
            pending = m;
            var p = Target;
            if (p != null && Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1;
            repeats = raging && m == Move.Plunge ? 1 : 0;
            if (m == Move.Plunge) { state = State.Rise; timer = plungeRise; }
            else { state = State.Tell; timer = tellTime; Tell(); }
            Sfx.Play("hoo", pos, 0.7f, m == Move.Plunge ? 0.7f : 1.2f);
        }

        float MinX => 1.5f + size.x * 0.5f;
        float MaxX => World.Grid.Width - 1.5f - size.x * 0.5f;

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (HoldCounterPose(dt, false)) return;
            var p = Target;
            timer -= dt;
            bob += dt;
            if (!raging && HealthFraction <= rageAt && (state == State.Hover || state == State.Spent))
            {
                raging = true;
                restScale *= rageRest;
                Fx.Shake(0.35f);
                Fx.Sparks(Center, Frost, 16, 5f);
                Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.6f), "!!", new Color(0.7f, 0.9f, 1f), 0.8f);
                Sfx.Play("shatter", pos, 1f, 0.7f);
            }
            switch (state)
            {
                case State.Hover:
                case State.Rest:
                {
                    // to one side of the player (the side she is on), just over a jump's reach of the floor
                    float tx = pos.x;
                    if (p != null)
                    {
                        int side = pos.x >= p.pos.x ? 1 : -1;
                        tx = p.pos.x + side * sideOffset;
                        if (tx < MinX || tx > MaxX) tx = p.pos.x - side * sideOffset;
                        if (Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1;
                    }
                    tx = Mathf.Clamp(tx, MinX, MaxX);
                    var to = new Vector2(tx, floorY + hoverHeight + Mathf.Sin(bob * 2.2f) * 0.15f);
                    pos = Vector2.MoveTowards(pos, to, driftSpeed * dt);
                    if (state == State.Hover && timer <= 0f && p != null && !holdMoves)
                    {
                        int k = NextMove(0, 0, 1, 2);
                        Begin(k <= 1 ? Move.Spikes : k == 2 ? Move.Orb : Move.Plunge);
                    }
                    if (state == State.Rest && timer <= 0f) { state = State.Hover; timer = Rest(restTime); }
                    break;
                }
                case State.Tell:
                    if (World.Frame % 3 == 0) Fx.Sparks(new Vector2(pos.x + facing * 0.6f, pos.y + (pending == Move.Orb ? size.y + 0.5f : 0.2f)), Frost, 1, 2f);
                    if (timer <= 0f) Act(p);
                    break;
                case State.Orb:
                    if (timer <= 0f) { state = State.Rest; timer = 0.25f; }
                    break;
                case State.Rise:
                {
                    // up over the player
                    float tx = p != null ? Mathf.Clamp(p.pos.x, MinX, MaxX) : pos.x;
                    var to = new Vector2(tx, floorY + hoverHeight + 2.6f);
                    pos = Vector2.MoveTowards(pos, to, 14f * dt);
                    if (timer <= 0f) { state = State.Hang; timer = plungeHang; Tell(); Sfx.Play("crack", pos, 0.8f, 1.3f); }
                    break;
                }
                case State.Hang:
                    if (World.Frame % 4 == 0) Fx.Sparks(new Vector2(pos.x, pos.y), Frost, 1, 2f);
                    if (timer <= 0f) { state = State.Plunge; plungeHurt = false; vel = new Vector2(0f, -plungeSpeed); }
                    break;
                case State.Plunge:
                {
                    var b = new Body { pos = pos, vel = new Vector2(0f, -plungeSpeed), hw = size.x * 0.5f, h = size.y };
                    BodyPhysics.Move(World.Grid, ref b, dt, false);
                    pos = b.pos;
                    if (p != null && !plungeHurt && Overlaps(p))
                    {
                        plungeHurt = true;
                        if (p.TakeDamage(new DamageInfo(contactDamage, DamageType.Contact, this, new Vector2((p.pos.x >= pos.x ? 1 : -1) * 7f, 6f), displayName)))
                            IceSpike.Chill(p, 0.6f);
                    }
                    if (b.landed || b.grounded || pos.y <= floorY + 0.01f) Landed();
                    break;
                }
                case State.Spent:
                    if (timer <= 0f)
                    {
                        if (repeats > 0 && p != null) { repeats--; state = State.Rise; timer = plungeRise * 0.7f; Sfx.Play("hoo", pos, 0.7f, 0.7f); }
                        else { state = State.Rest; timer = 0.2f; }
                    }
                    break;
            }
        }

        void Act(PlayerController p)
        {
            if (pending == Move.Spikes)
            {
                RaiseSpikes(p, facing);
                if (raging) RaiseSpikes(p, 0);          // ... and from the far wall towards the player as well
                state = State.Rest; timer = 0.7f;
            }
            else if (pending == Move.Orb)
            {
                ThrowOrb(p);
                state = State.Orb; timer = 0.45f;
            }
        }

        /// <summary>A row of spikes: from under her towards the player and on past them ('dir' = +1 right); dir 0 =
        /// from the far wall behind the player back towards them.</summary>
        void RaiseSpikes(PlayerController p, int dir)
        {
            var g = World.Grid;
            float x0; int d;
            if (dir != 0) { x0 = pos.x; d = dir; }
            else
            {
                d = p != null && p.pos.x < pos.x ? 1 : -1;            // the player is that way from the far wall
                x0 = d > 0 ? 1.6f : g.Width - 1.6f;
            }
            int n = 0;
            for (float x = x0; n < spikesMax; x += d * spikeStep, n++)
            {
                if (x < 1.2f || x > g.Width - 1.2f) break;
                int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(floorY + 0.1f);
                if (g.IsSolid(cx, cy)) break;
                var s = World.SpawnById(spikeId, new Vector2(x, floorY)) as IceSpike;
                if (s != null) s.Arm(n * spikeDelay);
            }
            Sfx.Play("crack", pos, 0.9f, 1.2f);
        }

        void ThrowOrb(PlayerController p)
        {
            Vector2 from = new Vector2(pos.x, pos.y + size.y + 0.4f);
            var s = FireShot(from, Vector2.zero, orbId);
            if (s == null) return;
            Vector2 to = p != null ? new Vector2(p.pos.x, p.pos.y + 0.3f) : from + Vector2.down * 3f;
            s.vel = Lob(from, to, s.fall, orbFlight);
            Sfx.Play("throw", pos, 1f, 0.7f);
        }

        void Landed()
        {
            pos.y = Mathf.Max(floorY, pos.y);
            vel = Vector2.zero;
            state = State.Spent; timer = spentTime;
            Fx.Shake(0.5f);
            Fx.Debris(pos, Frost, 12);
            Shockwave(shockSpeed, Frost);
            Sfx.Play("shatter", pos, 1f, 0.6f);
            Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.5f), "SPENT", new Color(0.8f, 0.95f, 1f), spentTime * 0.8f);
        }

        /// <summary>Stomped again and again: the player is frozen where they stand and thrown off.</summary>
        protected override void OnGreedyStomp(PlayerController p, int away)
        {
            var throwOff = new Vector2(away * 6f, 9f);
            if (p.TakeDamage(new DamageInfo(1, DamageType.Contact, this, throwOff, displayName + "'s frost"))) IceSpike.Chill(p, freezeOnStomp);
            else p.Shove(throwOff, 0.2f);
            Fx.Sparks(new Vector2(pos.x, pos.y + size.y), Frost, 12, 4f);
            Fx.Shake(0.3f);
            Sfx.Play("shatter", pos, 1f, 1.3f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 6) return;
            int f;
            switch (state)
            {
                case State.Tell: f = pending == Move.Orb ? 3 : 2; break;
                case State.Orb: f = 3; break;
                case State.Rise: case State.Hang: case State.Plunge: f = 4; break;
                case State.Spent: f = 5; break;
                default: f = (int)(Time.time * 2f) % 2; break;
            }
            sr.sprite = frames[f];
            // the orb is seen over her head while she raises it
            if (raging && sr.color.g > 0.5f) sr.color = new Color(0.82f, 0.92f, 1f, sr.color.a);
        }
    }
}
