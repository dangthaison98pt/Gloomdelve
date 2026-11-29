using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Drowned Grotto: a glowing jellyfish. It drifts up and down its pool and, when a swimmer is near, slowly towards
    /// them. Its touch stings (always: it does not have to mean it). One stroke bursts it - but a blade is metal, and
    /// whoever strikes it while standing in the water takes the shock too. Strike it from the bank, from above, or
    /// throw something.
    /// </summary>
    public class Jelly : Enemy
    {
        public float driftSpeed = 0.9f;
        public float bobSpeed = 0.7f;
        [Tooltip("How far it notices a swimmer (tiles).")] public float sense = 5f;
        [Tooltip("Damage of the shock to whoever strikes it from the water.")] public int shockDamage = 1;
        public SpriteAnim animPulse;

        float bobT;
        public override bool Attacking => true;
        public override bool IsStompable => false;
        /// <summary>How many times it has shocked the one who struck it (tests).</summary>
        public static int Shocks;

        public override void OnSpawn()
        {
            base.OnSpawn();
            pos.y += 0.2f;
            bobT = (pos.x * 2.3f) % 6f;
            anim?.Play(animPulse);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var g = World.Grid;
            bool wet = g.InWater(pos.x, pos.y + size.y * 0.5f);
            if (!wet)
            {
                // stranded by the tide: it lies where it falls, still stinging
                var b = StepPhysics(dt, gravity * 0.5f);
                if (grounded) vel.x = 0f;
                CheckSpikes(b);
                return;
            }
            bobT += dt;
            float vy = Mathf.Sin(bobT * 1.3f) * bobSpeed;
            float vx = 0f;
            var p = Player;
            if (p != null && !p.IsDead && stunTimer <= 0f && g.InWater(p.pos.x, p.pos.y + p.size.y * 0.4f) && (p.Center - Center).sqrMagnitude < sense * sense)
            {
                var d = (p.Center - Center).normalized * driftSpeed;
                vx = d.x; vy += d.y;
            }
            vel = new Vector2(Mathf.MoveTowards(vel.x, vx, 3f * dt), Mathf.MoveTowards(vel.y, vy, 3f * dt));
            var body = new Body { pos = pos, vel = vel, hw = size.x * 0.5f, h = size.y };
            BodyPhysics.Move(g, ref body, dt, true);
            pos = body.pos; vel = body.vel;
            float surf = g.SurfaceNear(pos.x, pos.y + size.y * 0.5f);
            if (!float.IsNegativeInfinity(surf) && pos.y + size.y > surf - 0.05f) { pos.y = surf - 0.05f - size.y; if (vel.y > 0f) vel.y = 0f; }
        }

        public override void OnWhipped(PlayerController p, int damage, int dir)
        {
            // struck from the water: the shock runs up the blade
            if (p != null && !p.IsDead && World.Grid.InWater(p.pos.x, p.pos.y + p.size.y * 0.4f))
            {
                Shocks++;
                Fx.Sparks(p.Center, new Color(0.7f, 0.95f, 1f), 12, 5f);
                Fx.Text(p.Center + Vector2.up * 0.9f, "ZAP", new Color(0.7f, 0.95f, 1f), 0.8f);
                Sfx.Play("zap", pos, 0.8f);
                p.TakeDamage(new DamageInfo(shockDamage, DamageType.Contact, this, new Vector2(-dir * 3f, 3f), displayName));
            }
            base.OnWhipped(p, damage, dir);
        }

        protected override void Die(in DamageInfo d)
        {
            Fx.Sparks(Center, new Color(0.7f, 0.95f, 1f), 10, 4f);
            base.Die(d);
        }
    }
}
