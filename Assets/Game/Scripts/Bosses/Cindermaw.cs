using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Emberdeep's second boss (fought when the mines come third or fourth in a run - the Forge Brute guards them
    /// earlier): Cindermaw, a great furnace toad with a belly full of coals. A fight about its reach: its tongue
    /// finds you across the hall, and its fire punishes you for standing at its lips. It sits, turns to the player
    /// and works through its moves in random order (never the same twice running), none shared with the other
    /// bosses:
    ///  - Tongue (twice as often): its throat glows (the warning) and the tongue shoots out flat along the hall at
    ///    the height of its mouth - jump it. Whoever it catches is burnt and yanked in. A tongue
    ///    that reaches a wall sticks there: the toad sits pinned for a moment, and every blow on the tongue is a
    ///    blow on the toad - the opening. A stroke on the tongue while it shoots out makes it snap back.
    ///  - Leap: it leaps onto where the player stands. The landing sends a wave along the floor (jump it) and shakes
    ///    every crusher in the roof loose - they drop at once, on it too if it sits under one. Then it lies winded.
    ///  - Fire: it breathes a gout of flame along the floor in front of it, a few tiles out: no standing at its
    ///    lips. It cools down for a moment after.
    ///  - Belch: it coughs up ember bats, awake and flying (with three about it breathes fire instead).
    /// At half health it is hotter: shorter rests, its tongue comes twice running, and it leaps twice. It only
    /// hurts with its tongue, its fire and its landing. Stomped too often it puffs hot air and throws the player.
    /// </summary>
    public class Cindermaw : Boss
    {
        [Tooltip("Pictures: 0 sitting, 1 breathing (throat puffed), 2 throat glowing (the warning), 3 mouth wide (tongue, fire, belch), 4 leaping, 5 winded.")]
        public Sprite[] frames;
        public float restTime = 1.2f;
        public float tellTime = 0.6f;
        [Tooltip("Where its mouth is, from the bottom middle of its body (facing right).")] public Vector2 mouth = new Vector2(1.15f, 0.75f);
        [Header("Tongue")]
        public string tongueId = "cindermawtongue";
        public float tongueSpeed = 30f;
        public float tongueReach = 14f;
        public float tongueBack = 22f;
        [Tooltip("Pinned by its tongue stuck in a wall: the opening.")] public float stuckTime = 1.7f;
        public int tongueDamage = 2;
        [Header("Leap")]
        public float leapTime = 0.85f;
        public float leapGravity = 40f;
        public float shockSpeed = 9f;
        [Tooltip("Winded after a landing: an opening.")] public float windedTime = 1.1f;
        [Header("Fire")]
        public int flames = 4;
        public float flameStep = 0.9f;
        public float flameBurn = 0.9f;
        public float coolTime = 0.9f;
        [Header("Belch")]
        public string batId = "emberbat";
        public int bats = 2;
        public int maxBats = 3;
        [Header("Rage")]
        [Range(0, 1)] public float rageAt = 0.5f;
        public float rageRest = 0.75f;

        enum State { Sit, Tell, TongueOut, TongueStuck, TongueBack, Leap, Winded, Fire, Belch }
        enum Move { Tongue, Leap, Fire, Belch }
        State state;
        Move pending;
        float timer, tongueLen;
        int tongueDir, repeats;
        bool caught, raging, landedHurt;
        CindermawTongue tongue;

        /// <summary>Tests: it starts no move of its own.</summary>
        [System.NonSerialized] public bool holdMoves;
        public bool TongueOut => state == State.TongueOut;
        public bool TongueStuck => state == State.TongueStuck;
        public bool Leaping => state == State.Leap;
        public bool Winded => state == State.Winded;
        public bool Telling => state == State.Tell;
        public bool Raging => raging;
        /// <summary>Its tongue caught the player this lash.</summary>
        public bool Caught => caught;
        public bool Busy => state != State.Sit;

        /// <summary>Only the landing of a leap hurts to touch (the tongue and the fire judge for themselves).</summary>
        public override bool Attacking => state == State.Leap && vel.y < 0f;

        public override void OnSpawn()
        {
            base.OnSpawn();
            state = State.Sit; timer = 1.6f;
        }

        public void TongueNow() => Begin(Move.Tongue);
        public void LeapNow() => Begin(Move.Leap);
        public void FireNow() => Begin(Move.Fire);
        public void BelchNow() => Begin(Move.Belch);

        Vector2 Mouth => new Vector2(pos.x + facing * mouth.x, pos.y + mouth.y);

        void Begin(Move m)
        {
            pending = m;
            if (m == Move.Belch && CountAlive<Bat>() >= maxBats) pending = Move.Fire;
            var p = Target;
            if (p != null && Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1;
            repeats = raging && (pending == Move.Tongue || pending == Move.Leap) ? 1 : 0;
            state = State.Tell; timer = tellTime;
            Tell();
            Sfx.Play("toad", pos, 1f, pending == Move.Leap ? 0.5f : 0.4f);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (HoldCounterPose(dt)) return;
            var p = Target;
            timer -= dt;
            if (!raging && HealthFraction <= rageAt && state == State.Sit)
            {
                raging = true;
                restScale *= rageRest;
                Fx.Shake(0.35f);
                Fx.Embers(Center, 14);
                Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.6f), "!!", new Color(1f, 0.5f, 0.25f), 0.8f);
                Sfx.Play("flame", pos, 1f, 0.6f);
            }
            switch (state)
            {
                case State.Sit:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 30f * dt);
                    StepPhysics(dt, gravity);
                    if (p != null && Mathf.Abs(p.pos.x - pos.x) > 0.5f) facing = p.pos.x > pos.x ? 1 : -1;
                    if (timer <= 0f && p != null && grounded && !holdMoves)
                    {
                        int k = NextMove(0, 0, 1, 2, 3);
                        Begin(k <= 1 ? Move.Tongue : k == 2 ? Move.Leap : k == 3 ? Move.Fire : Move.Belch);
                    }
                    break;
                case State.Tell:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (p != null && Mathf.Abs(p.pos.x - pos.x) > 0.5f) facing = p.pos.x > pos.x ? 1 : -1;
                    if (World.Frame % 4 == 0) Fx.Embers(Mouth, 1);
                    if (timer <= 0f) Act(p);
                    break;
                case State.TongueOut:
                {
                    StepPhysics(dt, gravity);
                    float grow = tongueSpeed * dt;
                    float room = RoomAhead(tongueLen, grow);
                    tongueLen += Mathf.Min(grow, room);
                    LayTongue();
                    if (p != null && !caught && TipTouches(p))
                    {
                        // caught: burnt and yanked in towards the mouth
                        caught = true;
                        p.TakeDamage(new DamageInfo(tongueDamage, DamageType.Contact, this, new Vector2(-tongueDir * 9f, 6f), displayName + "'s tongue"));
                        Sfx.Play("gulp", pos, 1f, 0.8f);
                        state = State.TongueBack;
                        break;
                    }
                    if (room < grow)
                    {
                        // the tip slaps into the wall and sticks there
                        state = State.TongueStuck; timer = stuckTime;
                        Fx.Shake(0.3f);
                        Fx.Debris(tongue != null ? tongue.Tip : Mouth, new Color(0.9f, 0.4f, 0.4f), 8);
                        Sfx.Play("snap", pos, 1f, 0.6f);
                        Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.5f), "STUCK", new Color(1f, 0.9f, 0.5f), stuckTime * 0.8f);
                    }
                    else if (tongueLen >= tongueReach) state = State.TongueBack;
                    break;
                }
                case State.TongueStuck:
                    vel.x = 0f;
                    StepPhysics(dt, gravity);
                    LayTongue();
                    if (timer <= 0f) { state = State.TongueBack; Sfx.Play("gulp", pos, 0.8f, 1f); }
                    break;
                case State.TongueBack:
                    StepPhysics(dt, gravity);
                    tongueLen -= tongueBack * dt;
                    if (tongueLen <= 0.2f) { EndTongue(); AfterMove(p); }
                    else LayTongue();
                    break;
                case State.Leap:
                {
                    var b = StepPhysics(dt, leapGravity, 30f);
                    if (vel.y < 0f && p != null && !landedHurt && Overlaps(p))
                    {
                        landedHurt = true;
                        p.TakeDamage(new DamageInfo(contactDamage, DamageType.Contact, this, new Vector2((p.pos.x >= pos.x ? 1 : -1) * 7f, 7f), displayName));
                    }
                    if (b.landed || (grounded && vel.y <= 0f)) Land();
                    break;
                }
                case State.Winded:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) AfterMove(p);
                    break;
                case State.Fire:
                    vel.x = 0f;
                    StepPhysics(dt, gravity);
                    if (World.Frame % 3 == 0) Fx.Smoke(Mouth, 1);
                    if (timer <= 0f) { state = State.Sit; timer = Rest(restTime); }
                    break;
                case State.Belch:
                    vel.x = 0f;
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) { state = State.Sit; timer = Rest(restTime); }
                    break;
            }
        }

        void Act(PlayerController p)
        {
            switch (pending)
            {
                case Move.Tongue: StartTongue(); break;
                case Move.Leap: StartLeap(p); break;
                case Move.Fire: BreatheFire(); state = State.Fire; timer = coolTime + flames * 0.05f; break;
                case Move.Belch: Belch(p); state = State.Belch; timer = 0.6f; break;
            }
        }

        /// <summary>After a tongue or a leap: once more if it rages (the second comes quicker), else a rest.</summary>
        void AfterMove(PlayerController p)
        {
            if (repeats > 0 && p != null)
            {
                repeats--;
                if (Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1;
                state = State.Tell; timer = tellTime * 0.55f;
                Tell();
                Sfx.Play("toad", pos, 0.9f, 0.5f);
                return;
            }
            state = State.Sit; timer = Rest(restTime);
        }

        // ---- the tongue
        void StartTongue()
        {
            state = State.TongueOut;
            tongueDir = facing; tongueLen = 0.1f; caught = false;
            tongue = World.SpawnById(tongueId, Mouth) as CindermawTongue;
            if (tongue != null) tongue.boss = this;
            LayTongue();
            Sfx.Play("snap", pos, 1f, 0.9f);
        }

        void LayTongue()
        {
            if (tongue != null && !tongue.Dead) tongue.Lay(Mouth, tongueLen, tongueDir);
        }

        void EndTongue()
        {
            if (tongue != null && !tongue.Dead) tongue.Despawn();
            tongue = null; tongueLen = 0f;
        }

        /// <summary>How much further the tongue can go before its tip meets rock (at most 'want').</summary>
        float RoomAhead(float len, float want)
        {
            var g = World.Grid;
            Vector2 m = Mouth;
            for (float s = 0f; s <= want; s += 0.1f)
            {
                float x = m.x + tongueDir * (len + s + 0.15f);
                if (g.IsSolid(Mathf.FloorToInt(x), Mathf.FloorToInt(m.y))) return s;
            }
            return want;
        }

        /// <summary>Only the sticky tip catches: the length of tongue behind it lies harmless under a player who
        /// jumped it (they land on it and walk off).</summary>
        bool TipTouches(PlayerController p)
        {
            Vector2 tip = new Vector2(Mouth.x + tongueDir * tongueLen, Mouth.y);
            var r = new Rect(tip.x - 0.35f, tip.y - 0.3f, 0.7f, 0.6f);
            return r.Overlaps(p.Bounds);
        }

        /// <summary>Something struck the tongue. Pinned in a wall: a blow on the toad. Shooting out: it snaps back.</summary>
        public bool TongueStruck(in DamageInfo d)
        {
            if (Dead) return false;
            if (state == State.TongueOut) { state = State.TongueBack; Fx.Debris(tongue != null ? tongue.Tip : Mouth, new Color(0.9f, 0.4f, 0.4f), 5); Sfx.Play("hit", pos); return true; }
            if (state == State.TongueStuck) return TakeDamage(d);
            return false;
        }

        // ---- the leap
        void StartLeap(PlayerController p)
        {
            var g = World.Grid;
            float tx = p != null ? Mathf.Clamp(p.pos.x, 1.5f + size.x * 0.5f, g.Width - 1.5f - size.x * 0.5f) : pos.x;
            vel = Lob(pos, new Vector2(tx, pos.y), leapGravity, leapTime);
            grounded = false; landedHurt = false;
            state = State.Leap;
            Fx.Dust(pos, 6);
            Sfx.Play("boss_leap", pos, 1f, 0.5f);
        }

        void Land()
        {
            vel = Vector2.zero;
            state = State.Winded; timer = windedTime;
            Fx.Shake(0.55f);
            Fx.Dust(pos, 12);
            Shockwave(shockSpeed, new Color(1f, 0.55f, 0.3f));
            Sfx.Play("thud", pos, 1f, 0.5f);
            // every crusher in the roof is shaken loose
            foreach (var e in World.Entities) if (e is Crusher c && !c.Dead) c.Trip();
        }

        protected override void OnLandedDuringCounter() { if (state == State.Leap) Land(); }

        // ---- fire and bats
        void BreatheFire()
        {
            var g = World.Grid;
            for (int i = 0; i < flames; i++)
            {
                float x = pos.x + facing * (size.x * 0.5f + 0.5f + i * flameStep);
                if (g.IsSolid(Mathf.FloorToInt(x), Mathf.FloorToInt(pos.y + 0.2f))) break;
                var f = World.SpawnById("firepatch", new Vector2(x, pos.y)) as FirePatch;
                if (f != null) f.Arm(i * 0.05f, flameBurn);
            }
            Fx.Embers(Mouth, 10);
            Sfx.Play("flame", pos, 1f, 0.8f);
        }

        void Belch(PlayerController p)
        {
            int room = maxBats - CountAlive<Bat>();
            for (int i = 0; i < bats && room > 0; i++, room--)
            {
                var b = World.SpawnById(batId, Mouth + new Vector2(0f, 0.2f)) as Bat;
                if (b == null) continue;
                b.summoned = true;
                b.WakeNow();
                b.vel = new Vector2(facing * (4f + i * 1.5f), 3.5f + i * 1.5f);
            }
            Fx.Smoke(Mouth, 4);
            Fx.Embers(Mouth, 6);
            Sfx.Play("gulp", pos, 1f, 0.5f);
        }

        protected override void Die(in DamageInfo d)
        {
            EndTongue();
            base.Die(d);
        }

        /// <summary>Stomped again and again: it puffs up hot air under the player and throws them off, burnt.</summary>
        protected override void OnGreedyStomp(PlayerController p, int away)
        {
            var throwOff = new Vector2(away * 6f, 12f);
            if (!p.TakeDamage(new DamageInfo(contactDamage, DamageType.Fire, this, throwOff, displayName + "'s heat")))
                p.Shove(throwOff, 0.2f);
            Fx.Embers(new Vector2(pos.x, pos.y + size.y), 10);
            Fx.Shake(0.3f);
            Sfx.Play("flame", pos, 1f, 1.2f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 6) return;
            int f;
            switch (state)
            {
                case State.Tell: f = 2; break;
                case State.TongueOut: case State.TongueStuck: case State.TongueBack: case State.Fire: case State.Belch: f = 3; break;
                case State.Leap: f = 4; break;
                case State.Winded: f = 5; break;
                default: f = (int)(Time.time * 1.4f) % 2; break;
            }
            if (Countering) f = 3;
            sr.sprite = frames[f];
            if (raging && sr.color.g > 0.5f) sr.color = new Color(1f, 0.82f, 0.72f, sr.color.a);
        }
    }
}
