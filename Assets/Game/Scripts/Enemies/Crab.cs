using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Drowned Grotto: a crab as broad as a barrel, at home on the bank and on the bottom of a pool alike. It wanders
    /// sideways; when it sees the player on its own level it raises its claws (the tell) and scuttles at them, and only
    /// that rush pinches. Its shell is too hard to stomp - a foot just bounces off it - so it is the blade, two strokes,
    /// or a bomb.
    /// </summary>
    public class Crab : Enemy
    {
        public float speed = 1.4f;
        public float rushSpeed = 7f;
        [Tooltip("How far it sees the player on its own level (tiles).")] public float sight = 5f;
        public float windup = 0.45f, rush = 0.55f, recover = 0.8f;
        public SpriteAnim animWalk;
        public SpriteAnim animClaws;

        int rushDir = 1;
        /// <summary>How many times a stomp has bounced off its shell (tests).</summary>
        public int Bounced { get; private set; }

        public bool Rushing => melee == MeleePhase.Strike;

        public override void OnSpawn()
        {
            base.OnSpawn();
            anim?.Play(animWalk);
        }

        public override bool CounterStomp(PlayerController p)
        {
            // the shell turns the stomp: the player bounces off, the crab is not hurt
            Bounced++;
            p.Bounce(9f);
            Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.3f), "CLANK", new Color(0.95f, 0.75f, 0.6f), 0.6f);
            Sfx.Play("metal_clank", pos, 0.7f, 1.6f);
            return true;
        }

        protected override void OnMeleeStrike() { Sfx.Play("snap", pos, 0.8f, 0.9f); }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            bool wet = World.Grid.InWater(pos.x, pos.y + size.y * 0.5f);
            float mult = wet ? 0.6f : 1f;          // (slower on the bottom of a pool)
            bool sees = p != null && !p.IsDead && Mathf.Abs(p.pos.y - pos.y) < 1.2f && Mathf.Abs(p.pos.x - pos.x) < sight && SeesPlayer(sight);
            if (melee == MeleePhase.None && sees) rushDir = p.pos.x > pos.x ? 1 : -1;
            bool busy = Melee(dt, sees && stunTimer <= 0f, windup, rush, recover);
            float target;
            if (stunTimer > 0f) target = 0f;
            else if (melee == MeleePhase.Windup) { target = 0f; facing = rushDir; anim?.Play(animClaws); }
            else if (melee == MeleePhase.Strike) { target = BlockedAhead(rushDir) ? 0f : rushDir * rushSpeed * mult; facing = rushDir; anim?.Play(animClaws); }
            else
            {
                anim?.Play(animWalk);
                int step = busy ? 0 : PatrolStep();
                target = step * speed * mult;
            }
            vel.x = Mathf.MoveTowards(vel.x, target, 30f * dt);
            var b = StepPhysics(dt, wet ? gravity * 0.4f : gravity, wet ? 4f : 18f);
            if (b.hitLeft || b.hitRight) { if (melee == MeleePhase.None) facing = -facing; }
            CheckSpikes(b);
        }
    }
}
