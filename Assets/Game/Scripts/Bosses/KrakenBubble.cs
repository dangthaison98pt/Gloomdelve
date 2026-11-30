using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Kraken's bubble: a great wobbling bubble of seawater that drifts after the player. Two strokes of the blade
    /// burst it. Whoever it touches is caught inside - held, floating, unable to do anything but struggle (jump,
    /// again and again: a few struggles and it bursts, letting them go). Left to hold them, it bursts on its own after
    /// a moment and the squeeze hurts. Spawn it, set its owner, and give it a push.
    /// </summary>
    public class KrakenBubble : Entity, IHoldsPlayer
    {
        public float speed = 2.4f;
        [Tooltip("How fast it turns after the player (tiles/s each second).")] public float turn = 3.5f;
        [Tooltip("Spat out, it first slows for this long before it drifts after the player.")] public float launch = 0.4f;
        public float lifetime = 5f;
        [Tooltip("Holding someone, it bursts on its own after this long - and that hurts.")] public float holdTime = 2.2f;
        [Tooltip("Struggles (jump presses) that burst it from inside.")] public int struggles = 3;
        [Tooltip("Strokes of the blade that burst it from outside.")] public int hitsToPop = 2;
        public int damage = 1;

        [System.NonSerialized] public Entity owner;
        float life, age, held, wobble;
        int hits, struggled;
        PlayerController caught;

        public bool Holding => caught != null;
        /// <summary>Strokes it has taken (tests).</summary>
        public int Hits => hits;
        public override bool IsHazard => true;
        /// <summary>Bubbles that burst holding someone (they were hurt) / let them go (tests).</summary>
        public static int squeezed, escaped;

        public override void OnSpawn()
        {
            base.OnSpawn();
            life = lifetime; age = 0f; held = 0f; hits = 0; struggled = 0; caught = null; wobble = 0f;
        }

        public override void Tick(float dt)
        {
            var g = World.Grid;
            if (caught != null)
            {
                if (caught.IsDead || caught.restingIn != this) { caught = null; Burst(false); return; }
                held += dt;
                // it floats up a little with them inside (not into the roof)
                if (!g.IsSolid(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y + size.y + 0.1f))) pos.y += 0.5f * dt;
                Hold();
                if (World.Frame % 12 == 0) Fx.Bubbles(new Vector2(pos.x + Random.Range(-0.4f, 0.4f), pos.y + 0.3f), 1);
                if (held >= holdTime) Burst(true);
                return;
            }
            age += dt; life -= dt;
            if (life <= 0f) { Burst(false); return; }
            var p = World.Player;
            if (age < launch || p == null || p.IsDead) vel = Vector2.MoveTowards(vel, Vector2.zero, turn * 1.5f * dt);
            else
            {
                // after the player - and it keeps to the height of their chest (where a blade swung from the floor reaches it)
                Vector2 to = new Vector2(p.Center.x, p.pos.y + 0.62f) - new Vector2(Center.x, pos.y + size.y * 0.5f);
                vel = Vector2.MoveTowards(vel, to.normalized * speed, turn * dt);
            }
            // it drifts through the air; rock stops it
            Vector2 next = pos + vel * dt;
            if (g.IsSolid(Mathf.FloorToInt(next.x + Mathf.Sign(vel.x) * size.x * 0.5f), Mathf.FloorToInt(pos.y + size.y * 0.5f))) { vel.x = 0f; next.x = pos.x; }
            if (g.IsSolid(Mathf.FloorToInt(next.x), Mathf.FloorToInt(next.y)) || g.IsSolid(Mathf.FloorToInt(next.x), Mathf.FloorToInt(next.y + size.y))) { vel.y = 0f; next.y = pos.y; }
            pos = next;
            if (p != null && !p.IsDead && p.restingIn == null && !p.DashSafe && Overlaps(p)) Catch(p);
        }

        void Catch(PlayerController p)
        {
            caught = p; held = 0f; struggled = 0;
            p.restingIn = this; p.restAngle = 0f;
            p.motor.vel = Vector2.zero; p.vel = Vector2.zero;
            pos = new Vector2(p.pos.x, p.pos.y - 0.15f); prevPos = pos;
            Hold();
            Fx.Text(new Vector2(p.pos.x, p.pos.y + 1.8f), "TRAPPED", new Color(0.6f, 0.9f, 1f), 1f);
            Fx.Bubbles(p.Center, 6);
            Sfx.Play("splash", pos, 0.9f, 1.3f);
        }

        /// <summary>Keeps whoever is caught in the middle of it.</summary>
        void Hold()
        {
            if (caught == null) return;
            var at = new Vector2(pos.x, pos.y + 0.15f);
            caught.motor.pos = at; caught.motor.vel = Vector2.zero; caught.pos = at; caught.vel = Vector2.zero;
        }

        /// <summary>Jump pressed inside it: a struggle. Enough of them burst it.</summary>
        public void LetGo(PlayerController p)
        {
            struggled++;
            wobble = 0.25f;
            Fx.Bubbles(p.Center, 3);
            Sfx.Play("splash", pos, 0.5f, 1.6f);
            if (struggled >= struggles) Burst(false);
        }

        public string HeldPrompt(PlayerController p) => $"[jump]  Struggle free ({struggles - struggled})";

        void Burst(bool squeeze)
        {
            var p = caught;
            caught = null;
            if (p != null)
            {
                if (p.restingIn == this) p.restingIn = null;
                if (squeeze)
                {
                    squeezed++;
                    if (!p.TakeDamage(new DamageInfo(damage, DamageType.Contact, owner != null ? owner : this, new Vector2(0f, 6f), owner != null ? owner.displayName + "'s bubble" : "a bubble")))
                        p.Shove(new Vector2(0f, 6f), 0.15f);
                }
                else escaped++;
            }
            Fx.Splash(Center, 10);
            Fx.Bubbles(Center, 8);
            Sfx.Play("splash", pos, 1f, 1.1f);
            Despawn();
        }

        protected override void OnDespawn()
        {
            if (caught != null && caught.restingIn == this) caught.restingIn = null;
            caught = null;
            base.OnDespawn();
        }

        public override void OnWhipped(PlayerController p, int damage, int dir)
        {
            if (caught != null) return;
            hits++;
            wobble = 0.25f;
            vel = new Vector2(dir * 4.5f, 0.5f);          // a stroke knocks it back: room for the next one
            age = Mathf.Min(age, launch - 0.25f);         // (and it drifts back before it comes on again)
            Sfx.Play("hit", pos, 0.6f, 1.5f);
            if (hits >= hitsToPop) Burst(false);
        }

        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) => Burst(false);

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            wobble -= Time.deltaTime;
            float w = Mathf.Sin(Time.time * 7f) * 0.05f + (wobble > 0f ? Mathf.Sin(wobble * 60f) * 0.12f : 0f);
            float s = caught != null ? 1.25f : 1f;
            sr.transform.localScale = new Vector3(s * (1f + w), s * (1f - w), 1f);
        }
    }
}
