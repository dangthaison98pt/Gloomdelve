using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Drowned Grotto's trap: a whirlpool at the bottom of a pool. While it turns, it drags whoever swims near it
    /// towards its eye - not so hard that they cannot swim out of it - and the eye wrings them: a point of damage and
    /// thrown up towards the surface. It turns for a while and then slackens for a moment (the time to swim past);
    /// you can see which by how fast it spins. Loose things and the creatures of the water are drawn in too.
    /// It cannot be broken. The Deepjaw stirs up whirlpools of its own that last a little while (life).
    /// </summary>
    public class Whirlpool : Entity
    {
        [Tooltip("How far it drags (tiles from its eye).")] public float radius = 3.2f;
        [Tooltip("How hard it drags at its edge, rising towards its eye (tiles/s per second).")] public float pull = 16f;
        [Tooltip("Within this of its eye it wrings whoever is there.")] public float coreRadius = 0.7f;
        public int damage = 1;
        public float onTime = 4.5f, offTime = 2.2f;
        [Tooltip("Seconds it lasts (0 = for ever).")] public float life;
        public Sprite[] frames;

        float t, hitCooldown, spin, lived;
        public bool Turning { get; private set; } = true;
        public Vector2 Eye => new Vector2(pos.x, pos.y + 0.9f);
        public override bool IsHazard => true;
        /// <summary>How many times it has wrung someone (tests).</summary>
        public int Wrung { get; private set; }

        public override void OnSpawn()
        {
            base.OnSpawn();
            t = onTime * ((pos.x * 0.37f) % 1f);
        }

        public override void Tick(float dt)
        {
            t += dt; hitCooldown -= dt; lived += dt;
            if (life > 0f && lived >= life) { Fx.Bubbles(Eye, 8); Despawn(); return; }
            float cycle = onTime + offTime;
            Turning = (t % cycle) < onTime;
            spin += dt * (Turning ? 720f : 120f);
            if (!Turning) return;
            var g = World.Grid;
            if (World.Frame % 6 == 0) Fx.Bubbles(Eye + Random.insideUnitCircle * 0.8f, 1);
            if (World.Frame % 50 == 0) Sfx.Play("swirl", pos, 0.45f);
            var p = World.Player;
            if (p != null && !p.IsDead && g.InWater(p.pos.x, p.pos.y + p.size.y * 0.4f))
            {
                Vector2 to = Eye - p.Center;
                float d = to.magnitude;
                if (d < radius)
                {
                    float k = pull * (1.2f - 0.6f * d / radius);
                    p.Drift(to.normalized * k * dt);
                    if (d < coreRadius + 0.3f && hitCooldown <= 0f)
                    {
                        hitCooldown = 1.3f;
                        Wrung++;
                        Fx.Bubbles(p.Center, 8);
                        Sfx.Play("splash", pos, 0.8f, 0.7f);
                        p.TakeDamage(new DamageInfo(damage, DamageType.Generic, this, new Vector2(0f, 10f), displayName));
                    }
                }
            }
            foreach (var e in World.Entities)
            {
                if (e == this || e.Dead || e is PlayerController || e is Boss || e is Whirlpool || e is WaterView) continue;
                if (!(e is Item) && !(e is Enemy)) continue;
                Vector2 to = Eye - e.Center;
                float d = to.magnitude;
                if (d < radius && d > 0.2f && g.InWater(e.Center.x, e.Center.y)) e.vel += to.normalized * pull * 0.6f * dt;
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            if (frames != null && frames.Length > 0) sr.sprite = frames[Mathf.FloorToInt(spin / 90f) % frames.Length];
            float fade = life > 0f ? Mathf.Clamp01(Mathf.Min(lived, life - lived) / 0.5f) : 1f;
            var c = sr.color; c.a = (Turning ? 0.9f : 0.45f) * fade; sr.color = c;
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
    }
}
