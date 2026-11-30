using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Kraken's arm brought down on the floor. First only its shadow lies on the floor where it will fall (the
    /// warning), then it slams down - crushing whatever stands under it, however high it jumps - and lies there a
    /// moment: a blow on it is a blow on the Kraken. Then it is drawn back. Spawn it with its middle on the floor and
    /// call Arm(owner, dir, warn).
    /// Or the arm lashes out low along the floor from the Kraken (Lash): it shoots out its whole length in a blink,
    /// knee-high - jump it - and is drawn straight back.
    /// </summary>
    public class KrakenTentacle : Entity
    {
        public int damage = 2;
        public float fallTime = 0.12f;
        [Tooltip("Lying on the floor: the opening.")] public float lieTime = 1.4f;
        public float pullTime = 0.3f;
        [Tooltip("How high above the floor its fall reaches (a jump does not clear it).")] public float crushHeight = 2.6f;
        [Tooltip("Length of the arm in its picture (tiles): a shorter arm (a wall in the way) is drawn shorter.")] public float spriteLength = 5.5f;
        [Header("Lash")]
        [Tooltip("A lash shoots out its whole length in this long.")] public float lashTime = 0.16f;
        [Tooltip("... stays out this long ...")] public float lashHold = 0.22f;
        [Tooltip("How high above the floor a lash reaches (a jump clears it).")] public float lashHeight = 0.7f;
        public int lashDamage = 1;

        enum Phase { Warn, Fall, Lie, Pull, Lash, LashHold }
        Phase phase;
        float timer;
        int dir;
        Boss owner;
        bool struck;

        public bool Warning => phase == Phase.Warn;
        public bool Lying => phase == Phase.Lie;
        public bool Lashing => phase == Phase.Lash || phase == Phase.LashHold;
        /// <summary>It came down on the player (tests).</summary>
        public bool Struck => struck;
        public Rect CrushRect => new Rect(pos.x - size.x * 0.5f, pos.y, size.x, crushHeight);
        public override bool IsHazard => true;
        float Stretch => spriteLength > 0f ? size.x / spriteLength : 1f;
        public override bool CanBeHitByItems => phase == Phase.Lie;

        public void Arm(Boss by, int direction, float warn)
        {
            owner = by; dir = direction; phase = Phase.Warn; timer = warn; struck = false;
            if (sr != null) { sr.flipX = dir < 0; sr.color = new Color(0f, 0f, 0f, 0.35f); sr.transform.localPosition = Vector3.zero; }
        }

        /// <summary>Lashes out low along the floor at once (no shadow first: the Kraken's drawing back of the arm was the warning).</summary>
        public void Lash(Boss by, int direction)
        {
            owner = by; dir = direction; phase = Phase.Lash; timer = lashTime; struck = false;
            if (sr != null) { sr.flipX = dir < 0; sr.color = Color.white; }
            Sfx.Play("tentacle_lash", pos, 1f, 0.5f);
        }

        /// <summary>How far out the lash has reached (0..1 of its length).</summary>
        float LashOut => phase == Phase.Lash ? 1f - Mathf.Clamp01(timer / lashTime) : 1f;

        public override void Tick(float dt)
        {
            timer -= dt;
            if (owner == null || owner.Dead) { Despawn(); return; }
            switch (phase)
            {
                case Phase.Lash:
                case Phase.LashHold:
                {
                    // the part of the arm that is out, knee-high along the floor, from its root at the Kraken
                    float root = pos.x - dir * size.x * 0.5f, reach = size.x * LashOut;
                    var r = new Rect(dir > 0 ? root : root - reach, pos.y, reach, lashHeight);
                    var p = World.Player;
                    if (!struck && p != null && !p.IsDead && r.Overlaps(p.Bounds))
                    {
                        struck = true;
                        p.TakeDamage(new DamageInfo(lashDamage, DamageType.Contact, owner, new Vector2(dir * 7f, 5f), owner.displayName + "'s arm"));
                    }
                    if (timer <= 0f)
                    {
                        if (phase == Phase.Lash) { phase = Phase.LashHold; timer = lashHold; Fx.Dust(new Vector2(root + dir * size.x, pos.y), 4); }
                        else { phase = Phase.Pull; timer = pullTime; }
                    }
                    break;
                }
                case Phase.Warn:
                    if (World.Frame % 5 == 0) Fx.Dust(new Vector2(pos.x + Random.Range(-size.x * 0.5f, size.x * 0.5f), pos.y), 1);
                    if (timer <= 0f)
                    {
                        phase = Phase.Fall; timer = fallTime;
                        if (sr != null) sr.color = Color.white;
                    }
                    break;
                case Phase.Fall:
                    if (timer <= 0f)
                    {
                        phase = Phase.Lie; timer = lieTime;
                        Fx.Shake(0.45f);
                        Fx.Dust(pos, 10);
                        Fx.Splash(pos, 6);
                        Sfx.Play("thud", pos, 1f, 0.6f);
                        var p = World.Player;
                        if (p != null && !p.IsDead && CrushRect.Overlaps(p.Bounds))
                        {
                            struck = true;
                            p.TakeDamage(new DamageInfo(damage, DamageType.Crush, owner, new Vector2(dir * 6f, 6f), owner.displayName + "'s arm"));
                        }
                    }
                    break;
                case Phase.Lie:
                    if (timer <= 0f) { phase = Phase.Pull; timer = pullTime; }
                    break;
                case Phase.Pull:
                    if (timer <= 0f) { Despawn(); return; }
                    break;
            }
        }

        /// <summary>A blow on the arm lying on the floor is a blow on the Kraken.</summary>
        public override bool TakeDamage(in DamageInfo d) => phase == Phase.Lie && owner != null && owner.TakeDamage(d);
        public override void OnWhipped(PlayerController p, int damage, int dir)
        {
            if (phase != Phase.Lie || owner == null) return;
            if (owner.TakeDamage(new DamageInfo(damage, DamageType.Whip, p, Vector2.zero, "a blade"))) { Flash(); Fx.Blood(Center, new Color(0.9f, 0.35f, 0.4f), 5); }
        }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            switch (phase)
            {
                case Phase.Fall:
                    sr.transform.localPosition = new Vector3(0f, 3f * Mathf.Clamp01(timer / fallTime), 0f);
                    sr.transform.localScale = new Vector3(Stretch, 1f, 1f);
                    break;
                case Phase.Lash:
                {
                    // shooting out from its root: only the part that is out is drawn
                    float o = LashOut;
                    sr.transform.localPosition = new Vector3(-dir * size.x * 0.5f * (1f - o), 0f, 0f);
                    sr.transform.localScale = new Vector3(Stretch * Mathf.Max(0.05f, o), 0.8f, 1f);
                    break;
                }
                case Phase.LashHold:
                    sr.transform.localPosition = Vector3.zero; sr.transform.localScale = new Vector3(Stretch, 0.8f, 1f);
                    break;
                case Phase.Pull:
                    // drawn back towards the Kraken, thinning
                    float k = 1f - Mathf.Clamp01(timer / pullTime);
                    sr.transform.localPosition = new Vector3(-dir * size.x * 0.5f * k, 0f, 0f);
                    sr.transform.localScale = new Vector3(Stretch * (1f - k * 0.8f), 1f - k * 0.3f, 1f);
                    break;
                default:
                    sr.transform.localPosition = Vector3.zero; sr.transform.localScale = new Vector3(Stretch, 1f, 1f);
                    break;
            }
        }
    }
}
