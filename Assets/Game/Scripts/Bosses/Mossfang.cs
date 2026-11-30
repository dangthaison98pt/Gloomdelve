using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Mossroot's second boss (fought when the caverns come third or fourth in a run - the Broodmother guards them
    /// earlier): Mossfang, a great cobra grown over with moss. A fight about the floor and how far it reaches.
    /// Between its moves it slithers after the player to keep them near. Its moves come in random order (never
    /// the same twice running), none shared with the other bosses:
    ///  - Strike (twice as often): it rears back, hood spread - the warning - and lunges flat along the floor,
    ///    a long way, fangs first. Jump over its head as it comes (only the fangs hurt), or keep out of reach. A strike that ends in the
    ///    wall sinks its fangs into the stone: it hangs there stuck - the opening. One that falls short leaves it
    ///    only a moment to recover.
    ///  - Venom: it rears up and lobs globs of venom in an arc, on the player and to either side. Each leaves a
    ///    puddle that burns whoever steps in it for a few seconds: the floor gets smaller (the Antidote Vial makes
    ///    the puddles harmless).
    ///  - Tail slam: it whips its tail into the floor. A wave runs along the ground to each side (jump it), rocks
    ///    come down from the roof over the player and to either side, and the old arrow traps in the walls of the
    ///    den click back into place - they shoot whatever passes in front of them, the snake too.
    ///  - Eggs: it hisses and lays a clutch of eggs, flung out from its coils to either side. Each hatches a snake
    ///    after a few seconds - cut or stomp it first (with a full brood about it spits venom instead).
    /// At half health it rages: shorter rests, every strike is followed by a second one back the other way, and
    /// its venom comes five globs at a time. Only its fangs hurt, in a strike. Stomped too often it throws the
    /// player off with a swat of its hood.
    /// </summary>
    public class Mossfang : Boss
    {
        [Tooltip("Pictures: 0 idle, 1 idle (swaying), 2 reared back, 3 striking, 4-5 slithering, 6 rearing up to spit.")]
        public Sprite[] frames;
        public float restTime = 1.25f;
        public float tellTime = 0.6f;
        [Header("Slither")]
        public float slitherSpeed = 4.2f;
        [Tooltip("It closes in on the player until they are this near (tiles), then holds there.")] public float keepDistance = 5f;
        [Header("Strike")]
        public float strikeSpeed = 17f;
        [Tooltip("How far a strike carries it (tiles) unless a wall stops it first.")] public float strikeReach = 9.5f;
        [Tooltip("Fangs in the wall: the opening.")] public float stuckTime = 1.9f;
        [Tooltip("A strike that ends in the open: a short recovery.")] public float recoverTime = 0.7f;
        [Tooltip("Tell before the second strike of a raging double strike.")] public float secondTellTime = 0.35f;
        [Header("Venom")]
        public string globId = "venomglob";
        public int globs = 3;
        public int globsRaging = 5;
        public float globInterval = 0.2f;
        [Tooltip("How long a glob flies before it lands.")] public float globFlight = 0.85f;
        public float globSpacing = 2.6f;
        [Header("Tail slam")]
        public float shockSpeed = 9f;
        [Header("Hatchlings")]
        [Tooltip("The eggs it lays (each hatches a snake).")] public string eggId = "snakeegg";
        public int hatchlings = 2;
        [Tooltip("With this many snakes and eggs around it spits venom instead.")] public int maxBrood = 3;
        [Header("Rage")]
        [Range(0, 1)] public float rageAt = 0.5f;
        [Tooltip("Pauses between its moves once it rages (multiplied in).")] public float rageRest = 0.75f;

        static readonly Color VenomC = new Color(0.55f, 0.95f, 0.35f);
        enum State { Idle, Tell, Strike, Recover, Stuck, Spit, Slam, Hiss }
        enum Move { Strike, Spit, Slam, Hiss }
        State state;
        Move pending;
        float timer, slitherClock, spitT;
        float strikeFrom;
        int strikeDir, strikesLeft, globsLeft;
        bool struckPlayer, raging;

        /// <summary>Touching its body never hurts: in a strike only its fangs do (HeadBite) - so a strike is jumped,
        /// over its head as it comes, and its long body runs on harmlessly under the player.</summary>
        public override bool Attacking => false;
        /// <summary>Its fangs caught the player in this strike.</summary>
        public bool Bit => struckPlayer;
        public bool Striking => state == State.Strike;
        public bool Stuck => state == State.Stuck;
        public bool Raging => raging;
        public bool Telling => state == State.Tell;

        public override void OnSpawn()
        {
            base.OnSpawn();
            state = State.Idle; timer = 1.6f;
        }

        /// <summary>Tests: it starts no move of its own (only the ones asked for below).</summary>
        [System.NonSerialized] public bool holdMoves;

        // ---- test hooks: start a move at once
        public void StrikeNow() => Begin(Move.Strike);
        public void SpitNow() => Begin(Move.Spit);
        public void SlamNow() => Begin(Move.Slam);
        public void HissNow() => Begin(Move.Hiss);

        void Begin(Move m)
        {
            pending = m;
            if (m == Move.Hiss && Brood >= maxBrood) pending = Move.Spit;
            state = State.Tell; timer = tellTime;
            var p = Target;
            if (p != null && Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1;
            strikesLeft = pending == Move.Strike ? (raging ? 2 : 1) : 0;
            Tell();
            Sfx.Play("hiss", pos, pending == Move.Strike ? 0.9f : 0.7f, pending == Move.Strike ? 0.8f : 1f);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (HoldCounterPose(dt)) return;      // busy answering a stomp
            var p = Target;
            timer -= dt;
            if (!raging && HealthFraction <= rageAt && (state == State.Idle || state == State.Recover))
            {
                // half dead: it rages - its hood flushes, and everything comes faster
                raging = true;
                restScale *= rageRest;
                Fx.Shake(0.35f);
                Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.6f), "!!", new Color(1f, 0.45f, 0.3f), 0.8f);
                Sfx.Play("hiss", pos, 1f, 0.6f);
            }
            switch (state)
            {
                case State.Idle:
                {
                    // slithers after the player, until it is near enough
                    float want = 0f;
                    if (p != null)
                    {
                        float dx = p.pos.x - pos.x;
                        if (Mathf.Abs(dx) > 0.4f) facing = dx > 0f ? 1 : -1;
                        if (Mathf.Abs(dx) > keepDistance && !WallAhead(facing, 0.1f)) want = facing * slitherSpeed;
                    }
                    vel.x = Mathf.MoveTowards(vel.x, want, 30f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f && p != null && grounded && !holdMoves)
                    {
                        // strike (twice as often), venom, tail slam, hatchlings
                        int k = NextMove(0, 0, 1, 2, 3);
                        Begin(k <= 1 ? Move.Strike : k == 2 ? Move.Spit : k == 3 ? Move.Slam : Move.Hiss);
                    }
                    break;
                }
                case State.Tell:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (p != null && pending == Move.Strike && Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1;
                    if (timer <= 0f) Act(p);
                    break;
                case State.Strike:
                {
                    vel.x = strikeDir * strikeSpeed;
                    var b = StepPhysics(dt, gravity);
                    HeadBite(p);
                    if (b.hitLeft || b.hitRight || WallAhead(strikeDir, 0.05f)) { HitWall(); break; }
                    if (Mathf.Abs(pos.x - strikeFrom) >= strikeReach) { state = State.Recover; timer = recoverTime; vel.x = strikeDir * 4f; }
                    break;
                }
                case State.Recover:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 30f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) NextStrikeOrRest(p);
                    break;
                case State.Stuck:
                    vel.x = 0f;
                    StepPhysics(dt, gravity);
                    if (timer <= 0f)
                    {
                        // it tears its fangs out of the stone and turns round
                        facing = -strikeDir;
                        Fx.Dust(new Vector2(pos.x + strikeDir * (size.x * 0.5f + 0.4f), pos.y + 0.8f), 5);
                        NextStrikeOrRest(p);
                    }
                    break;
                case State.Spit:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    spitT -= dt;
                    if (globsLeft > 0 && spitT <= 0f && p != null)
                    {
                        LobGlob(p, (raging ? globsRaging : globs) - globsLeft);
                        globsLeft--; spitT = globInterval;
                    }
                    if (globsLeft <= 0 && timer <= 0f) { state = State.Idle; timer = Rest(restTime); }
                    break;
                case State.Slam:
                case State.Hiss:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) { state = State.Idle; timer = Rest(restTime); }
                    break;
            }
        }

        void Act(PlayerController p)
        {
            switch (pending)
            {
                case Move.Strike: StartStrike(); break;
                case Move.Spit:
                    state = State.Spit; globsLeft = raging ? globsRaging : globs; spitT = 0.05f;
                    timer = globsLeft * globInterval + 0.45f;
                    break;
                case Move.Slam: TailSlam(p); state = State.Slam; timer = 0.8f; break;
                case Move.Hiss: CallHatchlings(p); state = State.Hiss; timer = 0.5f; break;
            }
        }

        void StartStrike()
        {
            state = State.Strike;
            strikeDir = facing; strikeFrom = pos.x; struckPlayer = false;
            strikesLeft--;
            Sfx.Play("snap", pos, 0.9f, 0.7f);
            Fx.Dust(pos, 6);
        }

        /// <summary>After a strike: a raging Mossfang strikes once more, back the other way; otherwise it rests.</summary>
        void NextStrikeOrRest(PlayerController p)
        {
            if (strikesLeft > 0 && p != null)
            {
                facing = Mathf.Abs(p.pos.x - pos.x) > 0.3f ? (p.pos.x > pos.x ? 1 : -1) : -strikeDir;
                pending = Move.Strike; state = State.Tell; timer = secondTellTime;
                Tell();
                Sfx.Play("hiss", pos, 0.8f, 0.9f);
                return;
            }
            state = State.Idle; timer = Rest(restTime);
        }

        /// <summary>The head reaches a little past the body it is struck on: the fangs hurt there too.</summary>
        /// <summary>Where its fangs are in a strike: the head, low along the floor (it is drawn there), a little past
        /// the body - one tile high, so a jump clears it.</summary>
        Rect HeadRect => new Rect(strikeDir > 0 ? pos.x + 0.9f : pos.x - 2.05f, pos.y + 0.1f, 1.15f, 1f);

        void HeadBite(PlayerController p)
        {
            if (struckPlayer || p == null || p.IsDead || !HeadRect.Overlaps(p.Bounds)) return;
            struckPlayer = true;
            p.TakeDamage(new DamageInfo(contactDamage, DamageType.Contact, this, new Vector2(strikeDir * 8f, 7f), displayName + "'s fangs"));
        }

        void HitWall()
        {
            state = State.Stuck; timer = stuckTime; vel.x = 0f;
            Fx.Shake(0.45f);
            Fx.Dust(new Vector2(pos.x + strikeDir * (size.x * 0.5f + 0.3f), pos.y + 0.8f), 10);
            Sfx.Play("thud", pos, 1f, 0.6f);
            Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.5f), "STUCK", new Color(1f, 0.9f, 0.5f), stuckTime * 0.8f);
            DropFromCeiling(Mathf.FloorToInt(pos.x - strikeDir * 1.5f));      // the den shakes: a rock comes down behind it
        }

        void LobGlob(PlayerController p, int index)
        {
            // on the player first, then to either side, further out each pair
            int pair = (index + 1) / 2;
            float side = index == 0 ? 0f : (index % 2 == 1 ? -1f : 1f);
            var g = World.Grid;
            float tx = Mathf.Clamp(p.pos.x + side * pair * globSpacing, 1.5f, g.Width - 1.5f);
            Vector2 from = new Vector2(pos.x + facing * 1.2f, pos.y + size.y + 0.3f);
            var s = FireShot(from, Vector2.zero, globId);
            if (s == null) return;
            s.vel = Lob(from, new Vector2(tx, p.pos.y + 0.2f), s.fall, globFlight);
            Sfx.Play("throw", pos, 0.9f, 0.6f);
        }

        void TailSlam(PlayerController p)
        {
            Fx.Shake(0.55f);
            Shockwave(shockSpeed, VenomC);
            Sfx.Play("thud", pos, 1f, 0.55f);
            if (p != null)
            {
                int px = Mathf.FloorToInt(p.pos.x);
                int y0 = Mathf.FloorToInt(p.pos.y) + 2;
                DropFromCeiling(px, y0);
                DropFromCeiling(px - 3, y0);
                DropFromCeiling(px + 3, y0);
            }
            // the old traps of the den click back into place
            foreach (var e in World.Entities)
                if (e is ArrowTrap t && !t.Dead) t.Rearm();
            Sfx.Play("switch", pos, 0.8f, 0.7f);
        }

        /// <summary>Snakes and snake eggs about (the brood it may add to).</summary>
        int Brood => CountAlive<Snake>() + CountAlive<EggSac>();

        /// <summary>It lays a clutch of eggs from its coils, flung out to either side of it: each hatches a snake
        /// after a few seconds unless it is cut or stomped first.</summary>
        void CallHatchlings(PlayerController p)
        {
            int room = maxBrood - Brood;
            var g = World.Grid;
            for (int i = 0; i < hatchlings && room > 0; i++)
            {
                int side = i % 2 == 0 ? -facing : facing;          // behind it first, then in front
                float x = pos.x + side * (size.x * 0.5f + 0.3f);
                if (x < 1.5f || x > g.Width - 1.5f) { side = -side; x = pos.x + side * (size.x * 0.5f + 0.3f); }
                var e = World.SpawnById(eggId, new Vector2(x, pos.y + 0.6f));
                if (e is Enemy en) en.summoned = true;
                if (e != null) { e.vel = new Vector2(side * Random.Range(3.5f, 6f), 6f); e.grounded = false; }
                room--;
            }
            Fx.Debris(new Vector2(pos.x, pos.y + 0.8f), new Color(0.9f, 0.88f, 0.75f), 6);
            Sfx.Play("hiss", pos, 1f, 1.2f);
        }

        protected override void OnLandedDuringCounter() { }

        /// <summary>Stomped again and again: it throws the player off with a swat of its hood - it hurts.</summary>
        protected override void OnGreedyStomp(PlayerController p, int away)
        {
            var throwOff = new Vector2(away * 7f, 11f);
            if (!p.TakeDamage(new DamageInfo(contactDamage, DamageType.Contact, this, throwOff, displayName + "'s hood")))
                p.Shove(throwOff, 0.2f);
            Fx.Debris(new Vector2(pos.x, pos.y + size.y), VenomC, 8);
            Fx.Shake(0.3f);
            Sfx.Play("hiss", pos, 1f, 0.7f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 7) return;
            int f;
            switch (state)
            {
                case State.Tell: f = pending == Move.Spit ? 6 : 2; break;
                case State.Strike: case State.Stuck: f = 3; break;
                case State.Spit: f = 6; break;
                case State.Slam: f = 2; break;
                case State.Hiss: f = 2; break;
                default:
                    if (Mathf.Abs(vel.x) > 0.5f) { slitherClock += Time.deltaTime * Mathf.Abs(vel.x) * 0.9f; f = 4 + (int)slitherClock % 2; }
                    else f = 0 + (int)(Time.time * 1.6f) % 2;
                    break;
            }
            if (Countering) f = 2;
            sr.sprite = frames[f];
            // raging: its colours run hot (not while it flashes from a hit)
            if (raging && sr.color.g > 0.5f) sr.color = new Color(1f, 0.82f, 0.78f, sr.color.a);
        }
    }
}
