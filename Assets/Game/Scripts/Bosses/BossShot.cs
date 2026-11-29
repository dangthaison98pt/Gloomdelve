using UnityEngine;

namespace Gloomdelve
{
    /// <summary>A boss projectile: flies straight, hurts the player it touches, bursts on terrain. A whip crack destroys it.</summary>
    public class BossShot : Entity
    {
        public int damage = 1;
        public float lifetime = 4f;
        public Color burstColor = new Color(0.7f, 0.5f, 1f);
        [Tooltip("Turn the picture along the flight direction (art must point right): feathers, venom.")] public bool faceVelocity;
        [Tooltip("Mirror the picture when flying left (art must run right): shockwaves.")] public bool flipByVelocity;
        [Tooltip("The blade and blasts do nothing to it (the Rot Heart's tendril): it has to be avoided.")] public bool unbreakable;
        [Tooltip("Gravity on it (0 = it flies straight): a glob that is lobbed.")] public float fall;
        [Tooltip("Prefab id left where it lands on the floor (a lobbed glob of venom leaves a puddle). Empty = nothing.")] public string leaveOnLand = "";

        [System.NonSerialized] public Entity owner;
        /// <summary>Seconds it does not touch the player yet (a wave that starts inside the body of the boss that threw it).</summary>
        [System.NonSerialized] public float harmless;
        float life;

        public override void OnSpawn()
        {
            base.OnSpawn();
            life = lifetime;
            harmless = 0f;
        }

        public override void Tick(float dt)
        {
            life -= dt;
            harmless -= dt;
            if (fall > 0f) vel.y = Mathf.Max(vel.y - fall * dt, -20f);
            Vector2 v = vel;
            var b = new Body { pos = pos, vel = vel, hw = size.x * 0.5f, h = size.y };
            BodyPhysics.Move(World.Grid, ref b, dt, true);
            pos = b.pos;
            var p = World.Player;
            if (harmless <= 0f && p != null && !p.IsDead && Overlaps(p))
            {
                // the Antidote Vial: venom does one less (looked at here: the blow is put down to the boss that spat it)
                int dmg = damage;
                var run = RunSession.Current;
                if (displayName == "venom" && run != null && run.stats.venomGuard > 0f) dmg--;
                if (dmg <= 0) { Fx.Sparks(p.Center, new Color(0.6f, 1f, 0.5f), 6, 3f); Burst(); return; }
                p.TakeDamage(new DamageInfo(dmg, DamageType.Contact, owner, new Vector2(Mathf.Sign(v.x) * 5f, 4f),
                    owner != null ? owner.displayName : displayName));
                Burst();
                return;
            }
            if ((b.landed || b.grounded) && !string.IsNullOrEmpty(leaveOnLand)) World.SpawnById(leaveOnLand, new Vector2(pos.x, Mathf.Round(pos.y)));
            if (b.hitLeft || b.hitRight || b.hitCeiling || b.landed || b.grounded || life <= 0f) Burst();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            if (faceVelocity && vel.sqrMagnitude > 0.01f)
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
            if (flipByVelocity) sr.flipX = vel.x < 0f;
        }

        /// <summary>Recolours the shot (each boss has its own colour) and its burst.</summary>
        public void Tint(Color c)
        {
            burstColor = c;
            if (sr != null) sr.color = c;
        }

        void Burst()
        {
            Fx.Debris(Center, burstColor, 6);
            Despawn();
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { if (unbreakable) return; Sfx.Play("hit", pos); Burst(); }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { if (!unbreakable) Burst(); }
    }
}
