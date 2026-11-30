using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Tomb King's chamber: an upright sarcophagus with a gilded mask. Harmless by itself and in nobody's way
    /// (it is not solid). The King hides in one and bursts out of it; the lids rattle while it chooses, and the eyes
    /// of the mask it will come out of glow first. It can also open one to let a mummy walk out.
    /// Pictures: 0 closed, 1 eyes glowing, 2 open (lid off, dark inside).
    /// </summary>
    public class Sarcophagus : Entity
    {
        public Sprite[] frames;

        enum Look { Closed, Glowing, Open }
        Look look;
        float rattle, openFor;

        public override bool IsHazard => false;
        public bool Glowing => look == Look.Glowing;

        public override void OnSpawn()
        {
            base.OnSpawn();
            look = Look.Closed; rattle = 0f; openFor = 0f;
        }

        /// <summary>The lid shakes for this long.</summary>
        public void Rattle(float seconds) { rattle = Mathf.Max(rattle, seconds); }

        /// <summary>The eyes of its mask glow: the King is about to come out of this one.</summary>
        public void Glow(bool on) { look = on ? Look.Glowing : Look.Closed; }

        /// <summary>The lid comes off for a while (the King has burst out, or a mummy walks out).</summary>
        public void Open(float seconds)
        {
            look = Look.Open; openFor = seconds;
            Fx.Dust(new Vector2(pos.x, pos.y + 0.4f), 6);
            Sfx.Play("thud", pos, 0.6f, 1.2f);
        }

        public override void Tick(float dt)
        {
            rattle -= dt;
            if (look == Look.Open)
            {
                openFor -= dt;
                if (openFor <= 0f) look = Look.Closed;
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            if (frames != null && frames.Length >= 3) sr.sprite = frames[(int)look];
            sr.transform.localPosition = rattle > 0f ? new Vector3(Mathf.Sin(Time.time * 70f) * 0.04f, 0f, 0f) : Vector3.zero;
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { Sfx.Play("hit", pos, 0.5f, 0.6f); }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
    }
}
