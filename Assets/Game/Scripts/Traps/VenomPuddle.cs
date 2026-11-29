using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Left by a glob of Mossfang's venom where it lands: a green puddle on the floor. Stepping in it burns (one
    /// point; jumping over it is safe), and it stays a few seconds, so the floor of the den shrinks while it lasts.
    /// The Antidote Vial makes it harmless: the wearer only wades through it slowly. A blast clears it.
    /// </summary>
    public class VenomPuddle : Entity
    {
        public float lifetime = 5f;
        public int damage = 1;
        [Tooltip("With the Antidote Vial: no harm, only this much speed lost while standing in it.")] [Range(0, 0.9f)] public float slow = 0.4f;

        float life;

        public override bool IsHazard => true;

        public override void OnSpawn()
        {
            base.OnSpawn();
            life = lifetime;
            Fx.Debris(new Vector2(pos.x, pos.y + 0.1f), new Color(0.55f, 0.95f, 0.35f), 5);
        }

        public override void Tick(float dt)
        {
            life -= dt;
            if (life <= 0f) { Despawn(); return; }
            var p = World.Player;
            if (p == null || p.IsDead || !p.grounded || !Overlaps(p)) return;
            var run = RunSession.Current;
            if (run != null && run.stats.venomGuard > 0f) { p.Slow(slow, 0.25f); return; }
            p.TakeDamage(new DamageInfo(damage, DamageType.Contact, this, new Vector2((p.pos.x >= pos.x ? 1 : -1) * 4f, 7f), "venom"));
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            float a = Mathf.Clamp01(life / 1f);
            sr.color = new Color(1f, 1f, 1f, a);
            sr.transform.localScale = new Vector3(0.8f + 0.2f * a + Mathf.Sin(Time.time * 6f + pos.x) * 0.03f, 1f, 1f);
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { Despawn(); }
    }
}
