using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Sunfall's second boss (fought when the cliffs come third or fourth in a run - the Storm Hawk rules them
    /// earlier): Thunderhorn, a great storm ram whose curled horns gather lightning. It stays on the floor - it can
    /// always be reached - and works through its moves in random order (never the same twice running), none
    /// shared with the other bosses:
    ///  - Lightning (twice as often): it rears and its horns crackle. Glowing marks appear on the floor: one under
    ///    the player that slides after them for a moment and then stops, and others about the hall. A moment after
    ///    the marks stop, bolts come down on them from the sky. Walk off your mark once it stops. Calling them drains
    ///    it: it stands with its head hung for a moment - the opening.
    ///  - Bounds: it bounds at the player, three times, high leaps that land where the player was. Keep moving -
    ///    or run under it while it is high. The last landing makes it stumble.
    ///  - Toss (only when the player stands close in front of it): it lowers its head - the warning - and sweeps
    ///    its horns up, throwing whoever is in front of it into the air. Step back.
    /// At half health the storm is in it: shorter rests, five marks, four bounds. Only its bounds (coming down),
    /// its toss and its bolts hurt. Stomped too often it bucks the player off with a crackle of static.
    /// </summary>
    public class Thunderhorn : Boss
    {
        [Tooltip("Pictures: 0-1 standing, 2 rearing (horns crackling), 3 head low (the toss coming), 4 tossing, 5 in a bound, 6 drained / stumbling.")]
        public Sprite[] frames;
        public float restTime = 1.2f;
        public float tellTime = 0.6f;
        public float walkSpeed = 2.4f;
        [Tooltip("It walks up to the player until they are this near.")] public float keepDistance = 4f;
        [Header("Lightning")]
        public string boltId = "lightning";
        public int marks = 3;
        public int marksRaging = 5;
        [Tooltip("How long the player's mark slides after them before it stops.")] public float followTime = 0.9f;
        [Tooltip("From the marks stopping to the bolts.")] public float lockTime = 0.55f;
        [Tooltip("Head hung after calling the storm: the opening.")] public float drainedTime = 2.2f;
        [Header("Bounds")]
        public int bounds = 3;
        public int boundsRaging = 4;
        public float boundTime = 0.75f;
        public float boundGravity = 42f;
        public float stumbleTime = 1f;
        [Header("Toss")]
        [Tooltip("The toss is used only when the player is this near in front of it (from its front edge) - and its horns sweep just that far.")] public float tossRange = 1.3f;
        public float tossTell = 0.5f;
        public float tossRecover = 0.7f;

        enum State { Idle, Tell, Drained, Bound, Stumble, TossTell, Toss }
        enum Move { Lightning, Bound, Toss }
        State state;
        Move pending;
        float timer;
        int boundsLeft;
        bool raging, tossHit, boundHit;

        [System.NonSerialized] public bool holdMoves;
        /// <summary>Times something of it (a bound, its horns) struck the player (tests).</summary>
        [System.NonSerialized] public int hitsOnPlayer;
        /// <summary>Bounds it has leapt so far (tests).</summary>
        [System.NonSerialized] public int boundsLeapt;
        public bool Telling => state == State.Tell || state == State.TossTell;
        public bool Drained => state == State.Drained;
        /// <summary>Seconds left in what it is doing now (tests).</summary>
        public float TimeLeft => timer;
        public bool Bounding => state == State.Bound;
        public bool Stumbling => state == State.Stumble;
        public bool Tossing => state == State.Toss;
        public bool Raging => raging;
        public bool Busy => state != State.Idle;
        /// <summary>What it is doing now, by name (tests).</summary>
        public string StateName => state.ToString();

        public override bool Attacking => false;           // (it judges its own blows: the bound coming down, the toss)

        public override void OnSpawn()
        {
            base.OnSpawn();
            state = State.Idle; timer = 1.5f;
        }

        public void LightningNow() => Begin(Move.Lightning);
        public void BoundNow() => Begin(Move.Bound);
        public void TossNow() => Begin(Move.Toss);

        bool PlayerInFront(PlayerController p, float range) =>
            p != null && Mathf.Abs(p.pos.y - pos.y) < 1.6f && (p.pos.x - pos.x) * facing > 0f && Mathf.Abs(p.pos.x - pos.x) < range + size.x * 0.5f;

        void Begin(Move m)
        {
            var p = Target;
            if (p != null && Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1;
            pending = m;
            if (m == Move.Toss)
            {
                state = State.TossTell; timer = tossTell; tossHit = false;
                Tell();
                Sfx.Play("bull_bellow", pos, 0.8f, 1.4f);
                return;
            }
            state = State.Tell; timer = tellTime;
            Tell();
            if (m == Move.Lightning) Sfx.Play("zap", pos, 0.6f, 0.5f);
            else Sfx.Play("bull_bellow", pos, 0.8f, 1.1f);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (HoldCounterPose(dt)) return;
            var p = Target;
            timer -= dt;
            if (!raging && HealthFraction <= 0.5f && (state == State.Idle || state == State.Drained || state == State.Stumble))
            {
                raging = true;
                restScale *= 0.75f;
                Fx.Shake(0.35f);
                Fx.Sparks(Center, new Color(1f, 0.95f, 0.5f), 18, 6f);
                Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.6f), "!!", new Color(1f, 0.95f, 0.5f), 0.8f);
                Sfx.Play("zap", pos, 1f, 0.6f);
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
                        // a toss is only for a player who stands close in front of it; otherwise lightning (twice as often) or bounds
                        if (PlayerInFront(p, tossRange)) Begin(Move.Toss);
                        else { int k = NextMove(0, 0, 1); Begin(k <= 1 ? Move.Lightning : Move.Bound); }
                    }
                    break;
                }
                case State.Tell:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (pending == Move.Lightning && World.Frame % 3 == 0) Fx.Sparks(new Vector2(pos.x + facing * 0.6f, pos.y + size.y), new Color(1f, 0.95f, 0.5f), 1, 3f);
                    if (timer <= 0f)
                    {
                        if (pending == Move.Lightning) { CallLightning(p); state = State.Drained; timer = followTime + lockTime + drainedTime; }
                        else { boundsLeft = raging ? boundsRaging : bounds; StartBound(p); }
                    }
                    break;
                case State.Drained:
                case State.Stumble:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) { state = State.Idle; timer = Rest(restTime); }
                    break;
                case State.Bound:
                {
                    var b = StepPhysics(dt, boundGravity, 30f);
                    if (vel.y < 0f && !boundHit && p != null && Overlaps(p))
                    {
                        boundHit = true; hitsOnPlayer++;
                        p.TakeDamage(new DamageInfo(contactDamage, DamageType.Contact, this, new Vector2((p.pos.x >= pos.x ? 1 : -1) * 7f, 7f), displayName));
                    }
                    if (b.landed || (grounded && vel.y <= 0f))
                    {
                        vel = Vector2.zero;
                        Fx.Dust(pos, 8);
                        Fx.Shake(0.25f);
                        Sfx.Play("thud", pos, 0.9f, 0.8f);
                        if (--boundsLeft > 0 && p != null) StartBound(p);
                        else { state = State.Stumble; timer = stumbleTime; Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.5f), "STUMBLE", new Color(1f, 0.9f, 0.5f), stumbleTime * 0.8f); }
                    }
                    break;
                }
                case State.TossTell:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) { state = State.Toss; timer = 0.25f; Sfx.Play("heavy_swing", pos, 1f, 0.6f); Fx.Dust(new Vector2(pos.x + facing * size.x * 0.6f, pos.y), 6); }
                    break;
                case State.Toss:
                    StepPhysics(dt, gravity);
                    if (!tossHit && p != null && TossRect.Overlaps(p.Bounds))
                    {
                        tossHit = true; hitsOnPlayer++;
                        if (!p.TakeDamage(new DamageInfo(1, DamageType.Contact, this, new Vector2(facing * 4f, 14f), displayName + "'s horns")))
                            p.Shove(new Vector2(facing * 4f, 12f), 0.2f);
                    }
                    if (timer <= 0f) { state = State.Stumble; timer = tossRecover; }
                    break;
            }
        }

        /// <summary>Where its horns sweep in a toss: in front of it, from the floor to above its head - as far as the
        /// toss is ever used from (tossRange past its front edge), so a toss is never thrown at empty air.</summary>
        Rect TossRect
        {
            get
            {
                float w = size.x * 0.2f + tossRange + 0.3f;
                return new Rect(facing > 0 ? pos.x + size.x * 0.3f : pos.x - size.x * 0.3f - w, pos.y, w, size.y + 0.6f);
            }
        }

        void StartBound(PlayerController p)
        {
            var g = World.Grid;
            float tx = p != null ? p.pos.x : pos.x;
            tx = Mathf.Clamp(tx, 1.5f + size.x * 0.5f, g.Width - 1.5f - size.x * 0.5f);
            if (Mathf.Abs(tx - pos.x) > 0.3f) facing = tx > pos.x ? 1 : -1;
            vel = Lob(pos, new Vector2(tx, pos.y), boundGravity, boundTime);
            grounded = false; boundHit = false;
            state = State.Bound; boundsLeapt++;
            Fx.Dust(pos, 5);
            Sfx.Play("boss_leap", pos, 0.9f, 0.6f);
        }

        void CallLightning(PlayerController p)
        {
            var g = World.Grid;
            int n = raging ? marksRaging : marks;
            float floor = pos.y;
            // the player's own mark, which follows them
            if (p != null) Mark(p.pos.x, floor, followTime);
            // the others: spread over the hall, away from the player's, so there is room to step between
            for (int i = 1; i < n; i++)
            {
                float x = 2f;
                for (int tries = 0; tries < 12; tries++)
                {
                    x = Random.Range(2f, g.Width - 2f);
                    if (p == null || Mathf.Abs(x - p.pos.x) > 2.5f) break;
                }
                Mark(x, floor, 0f, followTime);
            }
            Fx.Sparks(new Vector2(pos.x, pos.y + size.y + 0.3f), new Color(1f, 0.95f, 0.5f), 10, 5f);
            LevelLighting.Flash(new Vector2(pos.x, pos.y + size.y), new Color(1f, 0.95f, 0.6f), 5f, 1f, 0.2f);
        }

        void Mark(float x, float floor, float follow, float extraLock = 0f)
        {
            var b = World.SpawnById(boltId, new Vector2(x, floor)) as LightningBolt;
            if (b != null) b.Arm(follow, lockTime + extraLock);
        }

        /// <summary>Stomped again and again: it bucks the player off with a crackle of static - it stings.</summary>
        protected override void OnGreedyStomp(PlayerController p, int away)
        {
            var throwOff = new Vector2(away * 7f, 10f);
            if (!p.TakeDamage(new DamageInfo(1, DamageType.Contact, this, throwOff, displayName + "'s static")))
                p.Shove(throwOff, 0.2f);
            Fx.Sparks(new Vector2(pos.x, pos.y + size.y), new Color(1f, 0.95f, 0.5f), 12, 5f);
            Fx.Shake(0.3f);
            Sfx.Play("zap", pos, 1f, 1.2f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 7) return;
            int f;
            switch (state)
            {
                case State.Tell: f = pending == Move.Lightning ? 2 : 3; break;
                case State.TossTell: f = 3; break;
                case State.Toss: f = 4; break;
                case State.Bound: f = 5; break;
                case State.Drained: case State.Stumble: f = 6; break;
                default: f = Mathf.Abs(vel.x) > 0.5f ? (int)(Time.time * 6f) % 2 : (int)(Time.time * 1.5f) % 2; break;
            }
            if (Countering) f = 4;
            sr.sprite = frames[f];
            if (raging && sr.color.g > 0.5f) sr.color = new Color(1f, 0.97f, 0.8f, sr.color.a);
        }
    }
}
