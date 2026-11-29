using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Drowned Grotto: a fish with too many teeth. It cruises its pool and pays no heed to anyone on the bank - but
    /// whoever comes into its water is seen: it shivers (the tell) and darts at them, and only the dart bites. A
    /// stroke kills it. Left on dry rock by the ebbing tide it flops about, and dies if the water does not come back.
    /// </summary>
    public class Piranha : Enemy
    {
        public float swimSpeed = 1.8f;
        public float dartSpeed = 7.5f;
        [Tooltip("How far it sees a swimmer (tiles).")] public float sight = 6f;
        public float tellTime = 0.3f;
        public float dartTime = 0.45f;
        public float restTime = 0.8f;
        [Tooltip("Seconds it lives on dry rock.")] public float airTime = 5f;
        public SpriteAnim animSwim;
        public SpriteAnim animBite;

        enum S { Cruise, Tell, Dart, Rest, Flop }
        S state;
        float timer, airT, bobT;
        Vector2 dartDir;

        public override bool Attacking => state == S.Dart;
        public override bool IsStompable => state == S.Flop && stompable;
        public bool Darting => state == S.Dart;
        public bool Stranded => state == S.Flop;

        public override void OnSpawn()
        {
            base.OnSpawn();
            pos.y += 0.25f;
            bobT = (pos.x * 1.7f) % 6f;
            anim?.Play(animSwim);
        }

        bool Wet => World.Grid.InWater(pos.x, pos.y + size.y * 0.5f);

        /// <summary>Moves through the water without gravity; never out over its surface.</summary>
        void Swim(float dt)
        {
            var g = World.Grid;
            var b = new Body { pos = pos, vel = vel, hw = size.x * 0.5f, h = size.y };
            BodyPhysics.Move(g, ref b, dt, true);
            if (b.hitLeft || b.hitRight) { facing = -facing; if (state == S.Dart) { state = S.Rest; timer = restTime; } }
            pos = b.pos; vel = b.vel;
            float surf = g.SurfaceNear(pos.x, pos.y + size.y * 0.5f);
            if (!float.IsNegativeInfinity(surf) && pos.y + size.y > surf - 0.08f) { pos.y = surf - 0.08f - size.y; if (vel.y > 0f) vel.y = 0f; }
        }

        bool SeesSwimmer(out PlayerController p)
        {
            p = Player;
            if (p == null || p.IsDead) return false;
            var g = World.Grid;
            if (!g.InWater(p.pos.x, p.pos.y + p.size.y * 0.4f)) return false;
            int mine = g.PoolAt(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y + size.y * 0.5f));
            int theirs = g.PoolAt(Mathf.FloorToInt(p.pos.x), Mathf.FloorToInt(p.pos.y + p.size.y * 0.4f));
            return mine >= 0 && mine == theirs && SeesPlayer(sight);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            timer -= dt;
            if (!Wet && state != S.Flop) { state = S.Flop; airT = airTime; vel = new Vector2(vel.x * 0.3f, 0f); anim?.Play(animBite); }
            switch (state)
            {
                case S.Flop:
                {
                    // on dry rock: it flops about; back in the water, it swims on
                    if (Wet) { state = S.Cruise; anim?.Play(animSwim); break; }
                    var b = StepPhysics(dt, gravity);
                    if (grounded) { vel.x = Mathf.MoveTowards(vel.x, 0f, 20f * dt); if (timer <= 0f) { vel = new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(3f, 5f)); grounded = false; timer = Random.Range(0.4f, 0.8f); facing = vel.x >= 0f ? 1 : -1; } }
                    if (CheckSpikes(b)) return;
                    airT -= dt;
                    if (airT <= 0f) { Fx.Smoke(Center, 2); Despawn(); }
                    return;
                }
                case S.Cruise:
                {
                    anim?.Play(animSwim);
                    bobT += dt;
                    vel.x = Mathf.MoveTowards(vel.x, facing * swimSpeed, 6f * dt);
                    vel.y = Mathf.Sin(bobT * 2.1f) * 0.6f;
                    if (stunTimer > 0f) vel = Vector2.zero;
                    else if (SeesSwimmer(out var p))
                    {
                        state = S.Tell; timer = tellTime;
                        facing = p.Center.x > Center.x ? 1 : -1;
                        OnMeleeWindup();
                    }
                    break;
                }
                case S.Tell:
                    vel = new Vector2(Mathf.Sin(timer * 90f) * 1.2f, 0f);         // it shivers
                    if (timer <= 0f)
                    {
                        var p = Player;
                        dartDir = p != null ? (p.Center - Center).normalized : new Vector2(facing, 0f);
                        if (dartDir.sqrMagnitude < 0.01f) dartDir = new Vector2(facing, 0f);
                        facing = dartDir.x >= 0f ? 1 : -1;
                        state = S.Dart; timer = dartTime;
                        anim?.Play(animBite);
                        Sfx.Play("snap", pos, 0.7f, 1.2f);
                    }
                    break;
                case S.Dart:
                    vel = dartDir * dartSpeed;
                    if (timer <= 0f) { state = S.Rest; timer = restTime; anim?.Play(animSwim); }
                    break;
                case S.Rest:
                    vel *= 1f - 4f * dt;
                    if (timer <= 0f) state = S.Cruise;
                    break;
            }
            Swim(dt);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            // a little tilt along the way it goes
            float a = state == S.Dart ? Mathf.Atan2(dartDir.y, Mathf.Abs(dartDir.x)) * Mathf.Rad2Deg * facing : state == S.Flop ? Mathf.Sin(Time.time * 18f) * 25f : 0f;
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(a, -40f, 40f));
        }
    }
}
