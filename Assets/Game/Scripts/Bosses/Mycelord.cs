using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Sporegloom's second boss (fought when the fungus forest comes third or fourth in a run - the Rot Heart rules
    /// it earlier): the Mycelord, a great mushroom that walks on its roots under a broad glowing cap. Unlike the Rot
    /// Heart it stands on the floor, and its hall is lit. It walks up to the player and stops a few steps short.
    /// Its moves come in random order (never the same twice running), none shared with the other bosses:
    ///  - Cap slam (only when the player is near it, on either side): it lifts its cap high - the warning - and
    ///    brings it down on the floor all round its stalk. Step out from under the cap. The slam drives the cap
    ///    into the ground: it stands stuck, its cap low - the opening.
    ///  - Spore pods: its cap swells and it lobs pods onto the floor, on the player and to either side. Each pod
    ///    throbs and after a few seconds a puffshroom grows out of it - cut or stomp the pod first. With a full
    ///    brood about it sends spores instead.
    ///  - Spores: its cap swells and it breathes out glowing spores that drift after the player, slowly, for a few
    ///    seconds. One touch stings; a cut bursts one. Outrun them or cut them down.
    /// At half health it rages: shorter rests, more pods and spores, and every slam breathes out two spores as
    /// well. Only the slam and the spores hurt. Stomped too often it shrugs the player off its cap.
    /// </summary>
    public class Mycelord : Boss
    {
        [Tooltip("Pictures: 0-1 walking, 2 cap raised (the slam coming), 3 cap slammed down (stuck), 4 cap swelling (pods or spores coming), 5 cap puffing.")]
        public Sprite[] frames;
        public float restTime = 1.2f;
        public float tellTime = 0.6f;
        public float walkSpeed = 2f;
        [Tooltip("It walks up to the player until they are this near (tiles from its middle), then holds there - out of reach of its own slam.")]
        public float keepDistance = 2.6f;
        [Header("Cap slam")]
        [Tooltip("The slam is used only when the player is this near (tiles from its middle, either side).")] public float slamRange = 3.4f;
        public float slamTell = 0.65f;
        [Tooltip("How far to each side of its middle the cap comes down.")] public float slamReach = 1.9f;
        [Tooltip("Cap in the ground: the opening.")] public float stuckTime = 1.7f;
        [Header("Spore pods")]
        public string podId = "sporepod";
        public int pods = 3;
        public int podsRaging = 4;
        [Tooltip("With this many puffshrooms and pods about it sends spores instead.")] public int maxBrood = 3;
        public float podFlight = 0.9f;
        public float podSpacing = 3f;
        [Header("Spores")]
        public string sporeId = "sporemote";
        public int spores = 4;
        public int sporesRaging = 6;
        [Tooltip("How fast the spores are breathed out (they slow down, then drift after the player).")] public float sporeLaunch = 5f;
        [Header("Rage")]
        [Range(0, 1)] public float rageAt = 0.5f;
        public float rageRest = 0.75f;

        static readonly Color SporeC = new Color(0.62f, 1f, 0.5f);
        enum State { Idle, Tell, Slam, Stuck, Puff }
        enum Move { Slam, Pods, Spores }
        State state;
        Move pending;
        float timer, walkClock;
        bool raging, slamHit;

        [System.NonSerialized] public bool holdMoves;
        /// <summary>Times its slam caught the player (tests).</summary>
        [System.NonSerialized] public int hitsOnPlayer;
        public bool Telling => state == State.Tell;
        public bool Stuck => state == State.Stuck;
        public bool Raging => raging;
        public bool Busy => state != State.Idle;
        public float TimeLeft => timer;
        public string StateName => state.ToString();
        /// <summary>Where its cap comes down in a slam (tests).</summary>
        public Rect SlamRect => new Rect(pos.x - slamReach, pos.y, slamReach * 2f, size.y + 0.4f);

        /// <summary>Touching it never hurts: its slam and its spores do.</summary>
        public override bool Attacking => false;

        public override void OnSpawn()
        {
            base.OnSpawn();
            state = State.Idle; timer = 1.5f; raging = false;
        }

        public void SlamNow() => Begin(Move.Slam);
        public void PodsNow() => Begin(Move.Pods);
        public void SporesNow() => Begin(Move.Spores);

        bool PlayerNear(PlayerController p) => p != null && Mathf.Abs(p.pos.y - pos.y) < 1.6f && Mathf.Abs(p.pos.x - pos.x) < slamRange;

        /// <summary>Puffshrooms and pods about (the brood it may add to).</summary>
        int Brood => CountAlive<Puffshroom>() + CountAlive<EggSac>();

        void Begin(Move m)
        {
            var p = Target;
            if (p != null && Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1;
            if (m == Move.Pods && Brood >= maxBrood) m = Move.Spores;
            pending = m;
            state = State.Tell; timer = m == Move.Slam ? slamTell : tellTime;
            Tell();
            if (m == Move.Slam) Sfx.Play("shroom_groan", pos, 0.9f, 0.7f);
            else Sfx.Play("shroom_groan", pos, 0.8f, 0.6f);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (HoldCounterPose(dt)) return;
            var p = Target;
            timer -= dt;
            if (!raging && HealthFraction <= rageAt && (state == State.Idle || state == State.Stuck || state == State.Puff))
            {
                raging = true;
                restScale *= rageRest;
                Fx.Shake(0.35f);
                Fx.Debris(new Vector2(pos.x, pos.y + size.y), SporeC, 14);
                Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.6f), "!!", SporeC, 0.8f);
                Sfx.Play("shroom_groan", pos, 1f, 0.45f);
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
                        // the slam only for a player near it; otherwise pods or spores
                        if (PlayerNear(p)) Begin(Move.Slam);
                        else Begin(NextMove(0, 1) == 0 ? Move.Pods : Move.Spores);
                    }
                    break;
                }
                case State.Tell:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (pending != Move.Slam && World.Frame % 4 == 0) Fx.Sparks(new Vector2(pos.x + Random.Range(-1.2f, 1.2f), pos.y + size.y), SporeC, 1, 2f);
                    if (timer <= 0f) Act(p);
                    break;
                case State.Slam:
                    StepPhysics(dt, gravity);
                    if (timer <= 0f)
                    {
                        state = State.Stuck; timer = stuckTime;
                        Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.3f), "STUCK", new Color(0.8f, 1f, 0.6f), stuckTime * 0.8f);
                    }
                    break;
                case State.Stuck:
                case State.Puff:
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
                case Move.Slam: CapSlam(p); break;
                case Move.Pods: LobPods(p); state = State.Puff; timer = 0.7f; break;
                case Move.Spores: BreatheSpores(); state = State.Puff; timer = 0.7f; break;
            }
        }

        void CapSlam(PlayerController p)
        {
            state = State.Slam; timer = 0.15f; slamHit = false;
            Fx.Shake(0.45f);
            Fx.Dust(new Vector2(pos.x - slamReach * 0.7f, pos.y), 6);
            Fx.Dust(new Vector2(pos.x + slamReach * 0.7f, pos.y), 6);
            Fx.Debris(new Vector2(pos.x, pos.y + 0.4f), SporeC, 8);
            Sfx.Play("thud", pos, 1f, 0.6f);
            if (p != null && !p.IsDead && SlamRect.Overlaps(p.Bounds))
            {
                slamHit = true; hitsOnPlayer++;
                int away = p.pos.x >= pos.x ? 1 : -1;
                p.TakeDamage(new DamageInfo(contactDamage, DamageType.Contact, this, new Vector2(away * 7f, 7f), displayName + "'s cap"));
            }
            if (raging) BreatheSpores(2);
        }

        void LobPods(PlayerController p)
        {
            var g = World.Grid;
            int n = Mathf.Min(raging ? podsRaging : pods, Mathf.Max(1, maxBrood - Brood));
            Vector2 from = new Vector2(pos.x, pos.y + size.y + 0.2f);
            float px = p != null ? p.pos.x : pos.x + facing * 3f;
            for (int i = 0; i < n; i++)
            {
                // on the player first, then to either side, further out each pair
                int pair = (i + 1) / 2;
                float side = i == 0 ? 0f : (i % 2 == 1 ? -1f : 1f);
                float tx = Mathf.Clamp(px + side * pair * podSpacing, 1.6f, g.Width - 1.6f);
                var e = World.SpawnById(podId, from);
                if (e == null) continue;
                float grav = 40f;
                if (e is Enemy en) { en.summoned = true; grav = en.gravity; }
                e.vel = Lob(from, new Vector2(tx, pos.y), grav, podFlight);
                e.grounded = false;
            }
            Fx.Debris(from, SporeC, 8);
            Sfx.Play("throw", pos, 0.9f, 0.6f);
        }

        void BreatheSpores(int count = 0)
        {
            int n = count > 0 ? count : raging ? sporesRaging : spores;
            Vector2 from = new Vector2(pos.x, pos.y + size.y);
            for (int i = 0; i < n; i++)
            {
                // a fan over its cap, from one side to the other
                float a = Mathf.Lerp(25f, 155f, n > 1 ? i / (float)(n - 1) : 0.5f) * Mathf.Deg2Rad;
                FireShot(from, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * sporeLaunch, sporeId);
            }
            Fx.Debris(from, SporeC, 6);
            Sfx.Play("spore_puff", pos, 0.9f, 1.3f);
        }

        /// <summary>Stomped again and again: it shrugs the player off its cap - it stings.</summary>
        protected override void OnGreedyStomp(PlayerController p, int away)
        {
            var throwOff = new Vector2(away * 7f, 10f);
            if (!p.TakeDamage(new DamageInfo(1, DamageType.Contact, this, throwOff, displayName + "'s cap")))
                p.Shove(throwOff, 0.2f);
            Fx.Debris(new Vector2(pos.x, pos.y + size.y), SporeC, 10);
            Fx.Shake(0.3f);
            Sfx.Play("shroom_groan", pos, 1f, 0.8f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 6) return;
            int f;
            switch (state)
            {
                case State.Tell: f = pending == Move.Slam ? 2 : 4; break;
                case State.Slam: case State.Stuck: f = 3; break;
                case State.Puff: f = 5; break;
                default:
                    if (Mathf.Abs(vel.x) > 0.3f) { walkClock += Time.deltaTime * Mathf.Abs(vel.x) * 1.4f; f = (int)walkClock % 2; }
                    else f = 0;
                    break;
            }
            if (Countering) f = 5;
            sr.sprite = frames[f];
            if (raging && sr.color.g > 0.5f) sr.color = new Color(0.9f, 1f, 0.85f, sr.color.a);
        }
    }
}
