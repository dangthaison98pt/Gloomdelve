using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// A small shrine of old stone with two empty niches side by side, in a side room of its own (template tag
    /// "dollshrine"). It is only on the mountain while the player carries the two little dolls from the dog's kennel
    /// and has not yet set them down here (LevelFactory: the second level of an area). Set in the niches, the dolls
    /// stay - hand in hand, for good - and the shrine gives a heart that stays too: one more in every run
    /// (Villagers.KeyDollHeart, RunSession.StartHealth). Once that is done the room is never there again.
    /// </summary>
    public class DollShrine : Entity, IInteractable
    {
        [Tooltip("The shrine with the dolls in their niches.")] public Sprite filled;
        [Tooltip("The heart on the card it gives.")] public Sprite heartIcon;

        public bool Given { get; private set; }

        /// <summary>The room is wanted on the mountain: the dolls are carried, and not given yet.</summary>
        public static bool Wanted => Villagers.HasKey(Villagers.KeyDolls) && !Villagers.HasKey(Villagers.KeyDollHeart);

        public string GetPrompt(PlayerController p)
        {
            if (Given) return null;
            return Villagers.HasKey(Villagers.KeyDolls) ? "[enter]  Set the two little dolls in the niches" : "Two little niches, side by side, empty.";
        }

        public void Interact(PlayerController p)
        {
            if (Given || !Villagers.HasKey(Villagers.KeyDolls)) return;
            Given = true;
            if (sr != null && filled != null) sr.sprite = filled;
            // the dolls stay here; a heart comes back, for good
            Villagers.TakeKey(Villagers.KeyDolls);
            Villagers.GiveKey(Villagers.KeyDollHeart);
            var run = RunSession.Current;
            if (run != null) { run.maxHealth += 1; run.health = Mathf.Min(run.maxHealth, run.health + 1); }
            Sfx.Play("heart_vessel", pos, 0.9f);
            Fx.Motes(Center, new Color(1f, 0.6f, 0.7f, 0.95f), 14, 0.5f, 0.8f);
            LevelLighting.Flash(Center, new Color(1f, 0.7f, 0.8f), 4f, 0.9f, 0.6f);
            var hud = GameDirector.Instance != null ? GameDirector.Instance.hud : null;
            if (hud != null)
                hud.Gain(Villagers.KeyDollHeart, "Lasting Heart", heartIcon, 1,
                    "The two little dolls stay in the shrine, hand in hand. One more heart - in this climb and in every one after it. It is yours for good.", true);
        }

        public override bool TakeDamage(in DamageInfo d) => false;
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
    }
}
