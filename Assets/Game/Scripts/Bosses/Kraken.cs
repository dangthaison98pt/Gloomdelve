using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Grotto's second boss (fought when the drowned caves come third or fourth in a run - the Deepjaw rules them
    /// earlier): the Kraken, a great coral-red octopus come up out of the sea onto the rock of its hall. It crawls on
    /// its arms after the player (it can always be reached) and keeps a few steps off. Its moves come in random order
    /// (never the same twice running), none shared with the other bosses:
    ///  - Bubble (twice as often): its mantle swells and it spits a great bubble of seawater (KrakenBubble) that
    ///    drifts after the player. Two strokes burst it; outrun it, or let it come and cut it. Whoever it touches is
    ///    caught inside, held floating - struggle (jump, again and again) to burst it, or it bursts on its own and the
    ///    squeeze hurts.
    ///  - Arm (only when the player is in front of it, within reach): it raises an arm high and its shadow falls on
    ///    the floor in front of it (the warning), then the arm comes down along the floor (KrakenTentacle) - a jump
    ///    does not clear it: get out from under the shadow, or behind it. The arm lies there a moment: every blow on
    ///    it is a blow on the Kraken.
    ///  - Lash (when the player is within an arm's length in front): it draws an arm back low behind it (the warning)
    ///    and lashes it out along the floor, knee-high - jump it. Read the arm: raised high with a shadow on the floor
    ///    means get out from under; drawn back low means jump.
    ///  - Ink: it squirts a cloud of black ink at the player (InkCloud). The ink does no harm, but it hangs there,
    ///    slows whoever wades through it and hides what drifts inside.
    /// A player caught in one of its bubbles is not left alone: it brings an arm down on the bubble at once (a longer
    /// warning: struggle free and get out from under it).
    /// At half health it rages: shorter rests, two bubbles at a time, and its arm comes down twice - the second on
    /// the other side if the player has slipped behind it. Stomped too often it shoves the player off with its arms.
    /// </summary>
    public class Kraken : Boss
    {
        [Tooltip("Pictures: 0-1 crawling, 2 mantle swollen (a bubble coming), 3 arm raised (the slam coming), 4 arm down, 5 squirting ink, 6 spitting, 7 arm drawn back low (the lash coming).")]
        public Sprite[] frames;
        public float restTime = 1f;
        public float tellTime = 0.55f;
        public float crawlSpeed = 2.2f;
        public float keepDistance = 4f;
        [Header("Bubble")]
        public string bubbleId = "krakenbubble";
        public float bubbleLaunch = 5f;
        public int bubbles = 2;
        public int bubblesRaging = 3;
        [Header("Arm")]
        public string armId = "krakententacle";
        [Tooltip("It brings an arm down only when the player is in front of it and this near (tiles from its middle).")] public float armRange = 6f;
        [Tooltip("The shadow on the floor before the arm comes down: the warning.")] public float armWarn = 0.7f;
        [Tooltip("How long the arm is (it comes down from just in front of the Kraken).")] public float armLength = 5.5f;
        [Tooltip("The shadow before the arm comes down on a player caught in a bubble: long enough to struggle free and get out.")] public float trapWarn = 0.95f;
        [Header("Lash")]
        public float lashTell = 0.45f;
        [Tooltip("How far a lash reaches along the floor from its front edge.")] public float lashLength = 6f;
        [Header("Ink")]
        public string inkId = "inkcloud";
        public float inkSpeed = 7f;
        [Header("Rage")]
        [Range(0, 1)] public float rageAt = 0.5f;
        public float rageRest = 0.75f;

        static readonly Color CoralC = new Color(1f, 0.5f, 0.5f);
        enum State { Idle, Tell, ArmTell, ArmDown, Spit, Squirt, LashTell, Lashing }
        enum Move { Bubble, Arm, Ink, Lash }
        State state;
        Move pending;
        float timer, crawlClock;
        bool raging, secondArm;
        KrakenTentacle arm;

        [System.NonSerialized] public bool holdMoves;
        public bool Telling => state == State.Tell || state == State.ArmTell || state == State.LashTell;
        public bool LashTelling => state == State.LashTell;
        public bool ArmDown => state == State.ArmDown;
        public bool Raging => raging;
        public bool Busy => state != State.Idle;
        public float TimeLeft => timer;
        public string StateName => state.ToString();
        /// <summary>The arm it has brought down (tests).</summary>
        public KrakenTentacle Arm => arm;

        public override bool Attacking => false;

        public override void OnSpawn()
        {
            base.OnSpawn();
            state = State.Idle; timer = 1.3f; raging = false; arm = null;
        }

        public void BubbleNow() => Begin(Move.Bubble);
        public void ArmNow() => Begin(Move.Arm);
        public void InkNow() => Begin(Move.Ink);
        public void LashNow() => Begin(Move.Lash);
        KrakenTentacle lash;
        /// <summary>The arm it has lashed out (tests).</summary>
        public KrakenTentacle LashArm => lash;

        bool PlayerInReach(PlayerController p) =>
            p != null && Mathf.Abs(p.pos.y - pos.y) < 2.5f && (p.pos.x - pos.x) * facing > 0f && Mathf.Abs(p.pos.x - pos.x) < armRange;

        void Begin(Move m, float warn = -1f)
        {
            var p = Target;
            if (p != null && Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1;
            pending = m;
            if (m == Move.Arm)
            {
                float w = warn > 0f ? warn : armWarn;
                state = State.ArmTell; timer = w; secondArm = false;
                LayArm(w);
                Sfx.Play("kraken_bellow", pos, 0.8f, 0.6f);
            }
            else if (m == Move.Lash)
            {
                state = State.LashTell; timer = lashTell;
                Sfx.Play("hiss", pos, 0.7f, 0.6f);
                Fx.Dust(new Vector2(pos.x - facing * 1.2f, pos.y), 4);
            }
            else
            {
                state = State.Tell; timer = tellTime;
                Sfx.Play(m == Move.Bubble ? "splash" : "ink_squirt", pos, 0.8f, m == Move.Bubble ? 0.6f : 0.5f);
            }
            Tell();
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (HoldCounterPose(dt)) return;
            var p = Target;
            timer -= dt;
            if (!raging && HealthFraction <= rageAt && state == State.Idle)
            {
                raging = true;
                restScale *= rageRest;
                Fx.Shake(0.35f);
                Fx.Blood(new Vector2(pos.x, pos.y + size.y), CoralC, 10);
                Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.6f), "!!", CoralC, 0.8f);
                Sfx.Play("kraken_bellow", pos, 1f, 0.5f);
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
                        if (Mathf.Abs(dx) > keepDistance && !WallAhead(facing, 0.1f)) want = facing * crawlSpeed;
                    }
                    vel.x = Mathf.MoveTowards(vel.x, want, 20f * dt);
                    StepPhysics(dt, gravity);
                    // a player caught in a bubble: the arm comes down on them at once, if they are within its reach
                    if (p != null && p.restingIn is KrakenBubble && grounded && PlayerInReach(p)) { Begin(Move.Arm, trapWarn); break; }
                    if (timer <= 0f && p != null && grounded && !holdMoves)
                    {
                        // near it: mostly the arm - raised to come down, or drawn back to lash; otherwise bubbles (twice as often) or ink
                        float r = Random.value;
                        if (PlayerInReach(p) && r < 0.4f) Begin(Move.Arm);
                        else if (PlayerInLash(p) && r < 0.75f) Begin(Move.Lash);
                        else { int k = NextMove(0, 0, 1); Begin(k <= 1 ? Move.Bubble : Move.Ink); }
                    }
                    break;
                }
                case State.LashTell:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) { LashOut(); state = State.Lashing; timer = lash != null ? lash.lashTime + lash.lashHold + lash.pullTime : 0.7f; }
                    break;
                case State.Lashing:
                    vel.x = 0f;
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) { lash = null; state = State.Idle; timer = Rest(restTime); }
                    break;
                case State.Tell:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f)
                    {
                        if (pending == Move.Bubble) { SpitBubbles(); state = State.Spit; timer = 0.5f; }
                        else { SquirtInk(p); state = State.Squirt; timer = 0.5f; }
                    }
                    break;
                case State.ArmTell:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) { state = State.ArmDown; timer = arm != null ? arm.fallTime + arm.lieTime + arm.pullTime : 1.8f; }
                    break;
                case State.ArmDown:
                    vel.x = 0f;
                    StepPhysics(dt, gravity);
                    if (timer <= 0f)
                    {
                        arm = null;
                        // raging: a second arm - on the other side if the player has slipped behind
                        if (raging && !secondArm && p != null && Mathf.Abs(p.pos.y - pos.y) < 2.5f && Mathf.Abs(p.pos.x - pos.x) < armRange)
                        {
                            secondArm = true;
                            facing = p.pos.x > pos.x ? 1 : -1;
                            state = State.ArmTell; timer = armWarn * 0.85f;
                            LayArm(armWarn * 0.85f);
                            Tell();
                            break;
                        }
                        state = State.Idle; timer = Rest(restTime);
                    }
                    break;
                case State.Spit:
                case State.Squirt:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) { state = State.Idle; timer = Rest(restTime); }
                    break;
            }
        }

        bool PlayerInLash(PlayerController p) =>
            p != null && Mathf.Abs(p.pos.y - pos.y) < 1.5f && (p.pos.x - pos.x) * facing > 0f && Mathf.Abs(p.pos.x - pos.x) < size.x * 0.5f + lashLength;

        /// <summary>An arm lashed out low along the floor in front of it (not into the wall).</summary>
        void LashOut()
        {
            var g = World.Grid;
            float start = pos.x + facing * (size.x * 0.5f - 0.2f);
            float len = lashLength;
            for (float d = 0.5f; d <= lashLength; d += 0.25f)
                if (g.IsSolid(Mathf.FloorToInt(start + facing * d), Mathf.FloorToInt(pos.y + 0.3f))) { len = d - 0.25f; break; }
            lash = World.SpawnById(armId, new Vector2(start + facing * len * 0.5f, pos.y)) as KrakenTentacle;
            if (lash == null) return;
            lash.size = new Vector2(len, lash.size.y);
            lash.Lash(this, facing);
        }

        /// <summary>The arm's shadow on the floor in front of it, from its front edge out (not into the wall).</summary>
        void LayArm(float warn = -1f)
        {
            var g = World.Grid;
            float start = pos.x + facing * (size.x * 0.5f - 0.2f);
            float len = armLength;
            for (float d = 0.5f; d <= armLength; d += 0.25f)
                if (g.IsSolid(Mathf.FloorToInt(start + facing * d), Mathf.FloorToInt(pos.y + 0.3f))) { len = d - 0.25f; break; }
            float mid = start + facing * len * 0.5f;
            arm = World.SpawnById(armId, new Vector2(mid, pos.y)) as KrakenTentacle;
            if (arm == null) return;
            arm.size = new Vector2(len, arm.size.y);
            arm.Arm(this, facing, warn > 0f ? warn : armWarn);
        }

        void SpitBubbles()
        {
            int n = raging ? bubblesRaging : bubbles;
            for (int i = 0; i < n; i++)
            {
                // out of its siphon, low: it drifts at the height of the player's chest, where a blade reaches it
                Vector2 from = new Vector2(pos.x + facing * 1.1f, pos.y + 0.15f);
                float a = (n == 1 ? 5f : -5f + i * 25f) * Mathf.Deg2Rad;
                var b = World.SpawnById(bubbleId, from) as KrakenBubble;
                if (b == null) continue;
                b.owner = this;
                b.vel = new Vector2(facing * Mathf.Cos(a), Mathf.Sin(a)) * bubbleLaunch;
            }
            Fx.Bubbles(new Vector2(pos.x + facing * 0.9f, pos.y + size.y * 0.6f), 6);
            Sfx.Play("splash", pos, 1f, 0.8f);
        }

        void SquirtInk(PlayerController p)
        {
            Vector2 from = new Vector2(pos.x + facing * 1f, pos.y + 0.6f);
            var c = World.SpawnById(inkId, from) as InkCloud;
            if (c == null) return;
            // it billows out to where the player stands (no further than 8 tiles), and hangs there
            float tx = p != null ? from.x + Mathf.Clamp(p.pos.x - from.x, -8f, 8f) : from.x + facing * 4f;
            float ty = (p != null ? p.pos.y : pos.y) + 0.9f;
            c.Send(new Vector2(tx, ty), 0.6f);
            if (raging) c.lifetime = 5f;
            Sfx.Play("splash", pos, 0.8f, 0.5f);
        }

        /// <summary>Stomped again and again: it shoves the player off with its arms.</summary>
        protected override void OnGreedyStomp(PlayerController p, int away)
        {
            var throwOff = new Vector2(away * 7f, 10f);
            if (!p.TakeDamage(new DamageInfo(1, DamageType.Contact, this, throwOff, displayName + "'s arms")))
                p.Shove(throwOff, 0.2f);
            Fx.Splash(new Vector2(pos.x, pos.y + size.y), 6);
            Fx.Shake(0.3f);
            Sfx.Play("splash", pos, 1f, 0.7f);
        }

        protected override void OnDespawn()
        {
            if (arm != null && !arm.Dead) arm.Despawn();
            if (lash != null && !lash.Dead) lash.Despawn();
            arm = null; lash = null;
            base.OnDespawn();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 8) return;
            int f;
            switch (state)
            {
                case State.Tell: f = pending == Move.Bubble ? 2 : 5; break;
                case State.ArmTell: f = 3; break;
                case State.ArmDown: f = 4; break;
                case State.Spit: f = 6; break;
                case State.Squirt: f = 5; break;
                case State.LashTell: f = 7; break;
                case State.Lashing: f = 4; break;
                default:
                    if (Mathf.Abs(vel.x) > 0.3f) { crawlClock += Time.deltaTime * Mathf.Abs(vel.x) * 1.5f; f = (int)crawlClock % 2; }
                    else f = (int)(Time.time * 1.5f) % 2;
                    break;
            }
            if (Countering) f = 3;
            sr.sprite = frames[f];
            if (raging && sr.color.g > 0.5f) sr.color = new Color(1f, 0.82f, 0.82f, sr.color.a);
        }
    }
}
