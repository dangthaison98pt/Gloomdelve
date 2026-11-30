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
        [Tooltip("When it bursts (on rock or on the player, not when cut down by the blade) it breaks into this many shots of 'Shatter Into', flying out all round. 0 = none.")] public int shatterCount;
        public string shatterInto = "";
        public float shatterSpeed = 7f;
        [Tooltip("Above 0: whoever it hits is frozen this long (a fur coat only slows them).")] public float chill;

        [Tooltip("Above 0: once 'Home Delay' has passed it steers after the player at 'Home Speed' - this is how fast it turns (tiles/s each second). A drifting spore.")]
        public float homing;
        public float homeSpeed = 2.6f;
        public float homeDelay = 0.4f;

        [System.NonSerialized] public Entity owner;
        float age;
        /// <summary>Seconds it does not touch the player yet (a wave that starts inside the body of the boss that threw it).</summary>
        [System.NonSerialized] public float harmless;
        float life;

        public override void OnSpawn()
        {
            base.OnSpawn();
            life = lifetime;
            harmless = 0f;
            age = 0f;
        }

        public override void Tick(float dt)
        {
            life -= dt;
            harmless -= dt;
            if (fall > 0f) vel.y = Mathf.Max(vel.y - fall * dt, -20f);
            age += dt;
            if (homing > 0f)
            {
                var t = World.Player;
                if (age < homeDelay || t == null || t.IsDead) vel = Vector2.MoveTowards(vel, Vector2.zero, homing * 1.5f * dt);      // thrown out, it slows
                else vel = Vector2.MoveTowards(vel, (t.Center - Center).normalized * homeSpeed, homing * dt);
            }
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
                bool hit = p.TakeDamage(new DamageInfo(dmg, DamageType.Contact, owner, new Vector2(Mathf.Sign(v.x) * 5f, 4f),
                    owner != null ? owner.displayName : displayName));
                if (hit && chill > 0f) IceSpike.Chill(p, chill);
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

        void Burst(bool shatter = true)
        {
            Fx.Debris(Center, burstColor, 6);
            if (shatter && shatterCount > 0 && !string.IsNullOrEmpty(shatterInto) && World != null)
            {
                Vector2 c = Center + Vector2.up * 0.15f;
                for (int i = 0; i < shatterCount; i++)
                {
                    float a = (90f + 360f * i / shatterCount) * Mathf.Deg2Rad;
                    var s = World.SpawnById(shatterInto, c) as BossShot;
                    if (s == null) continue;
                    s.vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * shatterSpeed; s.owner = owner; s.harmless = 0.05f;
                }
                Sfx.Play("shatter", pos, 0.8f, 1.1f);
            }
            Despawn();
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { if (unbreakable) return; Sfx.Play("hit", pos); Burst(false); }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { if (!unbreakable) Burst(); }
    }
}
