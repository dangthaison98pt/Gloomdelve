using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Tomb King's thrown khopesh. It flies out high - over the head of a player standing on the floor (a jump
    /// meets it) - to a wall or as far as it goes, stops and drops low, then flies back along the floor to the King
    /// (jump it). The blade does not break it. Spawn it, then Throw(dir, floorY, owner).
    /// </summary>
    public class Khopesh : Entity
    {
        public int damage = 1;
        public float speed = 11f;
        [Tooltip("How far it flies out at most (tiles) unless a wall stops it.")] public float reach = 12f;
        [Tooltip("Its height above the floor going out (over a standing player) ...")] public float highY = 1.3f;
        [Tooltip("... and coming back (jump it).")] public float lowY = 0.15f;
        [Tooltip("The pause at the turn, while it drops low.")] public float turnTime = 0.35f;
        public float spin = 900f;

        enum Phase { Out, Turn, Back }
        Phase phase;
        int dir;
        float floorY, startX, timer, angle;
        Entity owner;
        bool hitOut, hitBack;

        public override bool IsHazard => true;
        public bool Returning => phase == Phase.Back;
        public bool Turning => phase == Phase.Turn;
        public bool Out => phase == Phase.Out;
        /// <summary>Times it struck the player (tests).</summary>
        [System.NonSerialized] public int hits;

        public void Throw(int direction, float floor, Entity by)
        {
            dir = direction; floorY = floor; owner = by;
            phase = Phase.Out; startX = pos.x; hitOut = hitBack = false; hits = 0;
            pos = new Vector2(pos.x, floorY + highY); prevPos = pos;
        }

        public override void Tick(float dt)
        {
            var g = World.Grid;
            switch (phase)
            {
                case Phase.Out:
                {
                    float nx = pos.x + dir * speed * dt;
                    bool wall = g.IsSolid(Mathf.FloorToInt(nx + dir * size.x * 0.5f), Mathf.FloorToInt(pos.y + size.y * 0.5f));
                    if (wall || Mathf.Abs(nx - startX) >= reach) { phase = Phase.Turn; timer = turnTime; Sfx.Play("hit", pos, 0.6f, 0.7f); break; }
                    pos.x = nx;
                    break;
                }
                case Phase.Turn:
                    timer -= dt;
                    pos.y = Mathf.MoveTowards(pos.y, floorY + lowY, (highY - lowY) / turnTime * dt);
                    if (timer <= 0f) { phase = Phase.Back; pos.y = floorY + lowY; }
                    break;
                case Phase.Back:
                {
                    float home = owner != null && !owner.Dead ? owner.pos.x : startX;
                    int back = home > pos.x ? 1 : -1;
                    pos.x += back * speed * dt;
                    if ((home - pos.x) * back <= 0.2f) { Despawn(); return; }       // caught
                    if (g.IsSolid(Mathf.FloorToInt(pos.x + back * size.x * 0.5f), Mathf.FloorToInt(pos.y + size.y * 0.5f))) { Despawn(); return; }
                    break;
                }
            }
            var p = World.Player;
            if (p != null && !p.IsDead && Overlaps(p) && phase != Phase.Turn)
            {
                bool first = phase == Phase.Out ? !hitOut : !hitBack;
                if (first)
                {
                    if (phase == Phase.Out) hitOut = true; else hitBack = true;
                    hits++;
                    p.TakeDamage(new DamageInfo(damage, DamageType.Contact, owner != null ? owner : this, new Vector2(Mathf.Sign(p.pos.x - pos.x + 0.001f) * 5f, 5f),
                        owner != null ? owner.displayName + "'s khopesh" : displayName));
                }
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            angle -= spin * Time.deltaTime * (dir == 0 ? 1 : dir);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { Sfx.Play("hit", pos, 0.7f, 1.3f); }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
    }
}
