using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// A bolt of lightning called down by Thunderhorn. First a glowing mark on the floor - the warning. A mark
    /// that is told to follow the player slides after them for a moment (Follow), then stops where it is; the bolt
    /// comes down there a little later, from the top of the hall to the floor, a tile wide, and burns whoever stands
    /// in it. Walk off the mark once it stops. Spawn with World.SpawnById, then Arm.
    /// </summary>
    public class LightningBolt : Entity
    {
        [Tooltip("The glowing mark on the floor (the bolt itself is this entity's own picture, stretched to the hall's height).")]
        public Sprite markSprite;
        public int damage = 2;
        public float strikeTime = 0.22f;

        enum State { Mark, Locked, Strike }
        State state;
        float t, follow, height;
        bool struck;
        SpriteRenderer mark;

        public override bool IsHazard => true;
        public bool Locked => state != State.Mark;
        public bool Striking => state == State.Strike;
        /// <summary>The bolt burnt the player.</summary>
        public bool Hit => struck;

        public override void OnSpawn()
        {
            base.OnSpawn();
            state = State.Mark; t = 0.6f; follow = 0f; struck = false;
            if (mark == null && markSprite != null)
            {
                var go = new GameObject("Mark");
                go.transform.SetParent(transform, false);
                mark = go.AddComponent<SpriteRenderer>();
                mark.sprite = markSprite;
                if (sr != null) { mark.sortingLayerID = sr.sortingLayerID; mark.sortingOrder = sr.sortingOrder; mark.sharedMaterial = sr.sharedMaterial; }
            }
        }

        /// <summary>'followFor' seconds sliding after the player (0 = it stays where it was put), then 'lockFor' more
        /// seconds standing still before the bolt.</summary>
        public void Arm(float followFor, float lockFor)
        {
            follow = followFor; t = lockFor;
        }

        public override void Tick(float dt)
        {
            var p = World.Player;
            switch (state)
            {
                case State.Mark:
                    if (follow > 0f)
                    {
                        follow -= dt;
                        if (p != null && !p.IsDead) pos.x = Mathf.MoveTowards(pos.x, p.pos.x, 7f * dt);
                        if (follow <= 0f) { state = State.Locked; Sfx.Play("zap", pos, 0.4f, 1.6f); }
                    }
                    else state = State.Locked;
                    break;
                case State.Locked:
                    t -= dt;
                    if (t <= 0f) Strike();
                    break;
                case State.Strike:
                    t -= dt;
                    if (!struck && p != null && !p.IsDead && Mathf.Abs(p.pos.x - pos.x) < 0.45f + p.size.x * 0.5f)
                    {
                        struck = true;
                        p.TakeDamage(new DamageInfo(damage, DamageType.Fire, this, new Vector2((p.pos.x >= pos.x ? 1 : -1) * 5f, 6f), "lightning"));
                    }
                    if (t <= 0f) Despawn();
                    break;
            }
        }

        void Strike()
        {
            state = State.Strike; t = strikeTime;
            // from the floor up to the first rock overhead (or the top of the hall)
            var g = World.Grid;
            int x = Mathf.FloorToInt(pos.x), y = Mathf.FloorToInt(pos.y + 0.1f);
            while (y < g.Height - 1 && !g.IsSolid(x, y)) y++;
            height = Mathf.Max(1f, y - pos.y);
            Fx.Shake(0.25f);
            Fx.Sparks(new Vector2(pos.x, pos.y + 0.2f), new Color(1f, 0.95f, 0.5f), 10, 5f);
            LevelLighting.Flash(new Vector2(pos.x, pos.y + 1f), new Color(1f, 0.95f, 0.7f), 8f, 1.6f, 0.2f);
            Sfx.Play("zap", pos, 1f, 0.7f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (mark != null)
            {
                mark.enabled = state != State.Strike;
                float pulse = state == State.Locked ? 0.75f + 0.25f * Mathf.Sin(Time.time * 30f) : 0.55f + 0.2f * Mathf.Sin(Time.time * 10f);
                mark.color = new Color(1f, 1f, 1f, pulse);
            }
            if (sr != null)
            {
                sr.enabled = state == State.Strike;
                sr.transform.localScale = new Vector3(Mathf.Sin(Time.time * 60f) > 0f ? 1f : -1f, height, 1f);
            }
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
    }
}
