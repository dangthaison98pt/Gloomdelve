using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Kraken's ink: a thick black cloud squirted at the player. It billows on a few tiles, then hangs there a
    /// while and thins away. It does no harm, but whoever is in it wades as through mud - and it hides what is inside
    /// (a bubble drifting through it, say). Spawn it and give it a push.
    /// </summary>
    public class InkCloud : Entity
    {
        public float lifetime = 3.6f;
        [Tooltip("Pushed out, it slows to a hang in this long.")] public float drift = 0.6f;
        [Tooltip("How much slower the player is inside it (0.45 = 45%).")] [Range(0, 1)] public float slow = 0.45f;
        public Color color = new Color(0.08f, 0.05f, 0.12f);

        float life, age, sendTime;
        Vector2 from, to;

        public override bool IsHazard => false;

        /// <summary>Squirted: it billows from where it is to 'target' (its middle) in 'seconds', then hangs there.</summary>
        public void Send(Vector2 target, float seconds)
        {
            from = pos; to = new Vector2(target.x, target.y - size.y * 0.5f); sendTime = Mathf.Max(0.05f, seconds); vel = Vector2.zero;
        }
        public bool Holds(PlayerController p) => p != null && Overlaps(p) && life > 0.3f;

        public override void OnSpawn()
        {
            base.OnSpawn();
            life = lifetime; age = 0f; sendTime = 0f;
        }

        public override void Tick(float dt)
        {
            life -= dt; age += dt;
            if (life <= 0f) { Despawn(); return; }
            if (sendTime > 0f)
            {
                // billowing out to where it was sent, slowing as it gets there
                float k = Mathf.Clamp01(age / sendTime);
                pos = Vector2.Lerp(from, to, 1f - (1f - k) * (1f - k));
            }
            else
            {
                vel = Vector2.MoveTowards(vel, Vector2.zero, vel.magnitude / Mathf.Max(0.05f, drift) * dt * 1.2f + 0.5f * dt);
                pos += vel * dt;
            }
            var p = World.Player;
            if (p != null && !p.IsDead && Holds(p)) p.Slow(slow, 0.25f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            float grow = Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(age / 0.4f)) * (1f + Mathf.Sin(Time.time * 2f + pos.x) * 0.03f);
            sr.transform.localScale = new Vector3(grow, grow, 1f);
            float a = Mathf.Min(0.9f, life / 0.8f) * 0.9f;
            sr.color = new Color(color.r, color.g, color.b, a);
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) => Despawn();
    }
}
