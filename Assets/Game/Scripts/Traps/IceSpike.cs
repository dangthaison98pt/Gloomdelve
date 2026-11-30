using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// A spike of ice that bursts up out of the floor (Rimecaller's rows of them). First only frost glitters on the
    /// floor where it will come - the warning - then it shoots up, stands a moment and sinks back. Whoever it
    /// catches is hurt and frozen (a fur coat only slows). Spawn with World.SpawnById, then Arm(delay).
    /// </summary>
    public class IceSpike : Entity
    {
        public float warn = 0.45f;
        public float stand = 0.45f;
        public int damage = 1;
        public float freeze = 0.7f;

        enum State { Wait, Warn, Up, Stand, Down }
        State state;
        float t, k;
        bool struck;

        public override bool IsHazard => true;
        public bool Up => state == State.Up || state == State.Stand;

        public override void OnSpawn()
        {
            base.OnSpawn();
            state = State.Warn; t = warn; k = 0f; struck = false;
        }

        /// <summary>Waits 'delay' seconds before its warning starts.</summary>
        public void Arm(float delay) { if (delay > 0f) { state = State.Wait; t = delay; } }

        public override void Tick(float dt)
        {
            t -= dt;
            switch (state)
            {
                case State.Wait:
                    if (t <= 0f) { state = State.Warn; t = warn; }
                    return;
                case State.Warn:
                    if (World.Frame % 4 == 0) Fx.Sparks(new Vector2(pos.x + Random.Range(-0.35f, 0.35f), pos.y + 0.1f), new Color(0.75f, 0.92f, 1f), 1, 1.5f);
                    if (t <= 0f) { state = State.Up; t = 0.08f; Sfx.Play("ice_spike", pos, 0.5f, 1.6f); Fx.Debris(new Vector2(pos.x, pos.y + 0.2f), new Color(0.8f, 0.95f, 1f), 4); }
                    return;
                case State.Up:
                    k = Mathf.Clamp01(1f - t / 0.08f);
                    if (t <= 0f) { state = State.Stand; t = stand; k = 1f; }
                    break;
                case State.Stand:
                    if (t <= 0f) { state = State.Down; t = 0.18f; }
                    break;
                case State.Down:
                    k = Mathf.Clamp01(t / 0.18f);
                    if (t <= 0f) { Despawn(); return; }
                    break;
            }
            var p = World.Player;
            if (!struck && p != null && !p.IsDead && k > 0.4f && new Rect(pos.x - size.x * 0.4f, pos.y, size.x * 0.8f, size.y * k).Overlaps(p.Bounds))
            {
                struck = true;
                if (p.TakeDamage(new DamageInfo(damage, DamageType.Contact, this, new Vector2((p.pos.x >= pos.x ? 1 : -1) * 3f, 8f), "an ice spike")))
                    Chill(p, freeze);
            }
        }

        /// <summary>Freezes the player for a moment - or, through a fur coat, only slows them.</summary>
        public static void Chill(PlayerController p, float seconds)
        {
            var run = RunSession.Current;
            if (run != null && run.stats.coldResist > 0f) p.Slow(0.35f, seconds * 1.6f);
            else p.Freeze(seconds);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            sr.enabled = state != State.Wait && state != State.Warn;
            sr.transform.localScale = new Vector3(1f, Mathf.Max(0.01f, k), 1f);
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { if (Up) { state = State.Down; t = 0.18f; } }
    }
}
