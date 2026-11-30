using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Cindermaw's tongue, while it is out: a thing in the world of its own, so that the blade, a thrown rock or a
    /// bomb can strike it. It lies flat from the toad's mouth to its sticky tip at mouth height; the toad moves it
    /// (Lay) and takes it back. Whatever hits it is passed on to Cindermaw (TongueStruck): struck while it shoots
    /// out, it snaps back; struck while it is stuck in a wall, every blow is a blow on the toad.
    /// </summary>
    public class CindermawTongue : Enemy
    {
        public Sprite tipSprite;
        [System.NonSerialized] public Cindermaw boss;
        SpriteRenderer tip;
        float len;
        int dir = 1;

        public override bool Attacking => false;          // (the toad itself judges what the tip catches)
        public override bool IsStompable => false;
        public override bool TriggersTraps => false;

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (tip == null && tipSprite != null)
            {
                var go = new GameObject("Tip");
                go.transform.SetParent(transform, false);
                tip = go.AddComponent<SpriteRenderer>();
                tip.sprite = tipSprite;
                if (sr != null) { tip.sortingLayerID = sr.sortingLayerID; tip.sortingOrder = sr.sortingOrder + 1; tip.sharedMaterial = sr.sharedMaterial; }
            }
        }

        /// <summary>From the mouth ('from', at mouth height) this far ('length') in direction 'd' (+1 right).</summary>
        public void Lay(Vector2 from, float length, int d)
        {
            len = Mathf.Max(0.05f, length); dir = d;
            size = new Vector2(len, 0.4f);
            pos = new Vector2(from.x + d * len * 0.5f, from.y - 0.2f);
        }

        public Vector2 Tip => new Vector2(pos.x + dir * len * 0.5f, pos.y + 0.2f);

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (boss == null || boss.Dead) Despawn();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            sr.flipX = false;
            // the picture is one tile of tongue, stretched to its length; the tip sits at its end
            sr.transform.localScale = new Vector3(len, 1f, 1f);
            sr.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            if (tip != null) { tip.transform.localPosition = new Vector3(dir * len * 0.5f, 0.2f, 0f); tip.flipX = dir < 0; }
        }

        public override bool TakeDamage(in DamageInfo d) => boss != null && !boss.Dead && boss.TongueStruck(d);
        public override void OnWhipped(PlayerController p, int damage, int dir) =>
            TakeDamage(new DamageInfo(damage, DamageType.Whip, p, Vector2.zero, "a blade"));
    }
}
