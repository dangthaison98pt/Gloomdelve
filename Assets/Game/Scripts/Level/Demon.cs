using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Midnight Guest: a demon who stands in Brindlemoor's street by the gate - only when the player comes into
    /// the village between half past eleven at night and half past twelve, by their own clock (VillageClock.Midnight),
    /// and gone again when that hour is over. Spoken to, he talks; asked, he trades: his mail (a key item, Villagers.KeyMail)
    /// for two of the player's hearts, for ever. Worn, it takes one off every blow - never below one
    /// (PlayerController.TakeDamage). He sells it once.
    /// </summary>
    public class Demon : Entity, IInteractable, ISpeaker, IInteractChoices
    {
        [Tooltip("Picture of his mail (its row in his shop).")] public Sprite mailIcon;

        public const string Name = "The Midnight Guest";
        /// <summary>What the mail costs: hearts off the player's most, for good.</summary>
        public const int HeartPrice = 2;
        public const string MailName = "Midnight Mail";
        public const string MailText = "One less damage from every blow, never below one.";

        const string Lines =
            "Midnight in Brindlemoor. The one hour the stone forgets to watch. " +
            "I have something for a climber who keeps coming back - a coat of rings that takes the bite out of every blow. " +
            "Not for gold. Two of your hearts, and they stay with me for good.";
        const string DoneLines = "It suits you. Wear it well - you paid enough for it.";

        float t, gone = -1f;
        bool leaving;

        public string GetPrompt(PlayerController p) => leaving ? null : $"[enter]  {Name}";

        public string ChoiceTitle => Name;

        public string[] Choices(PlayerController p) => leaving ? null : new[] { "Talk", "Trade" };

        public void Choose(PlayerController p, int index)
        {
            if (index == 1) OpenShop();
            else Interact(p);
        }

        public void Interact(PlayerController p)
        {
            var hud = GameDirector.Instance != null ? GameDirector.Instance.hud : null;
            if (leaving || hud == null) return;
            Sfx.PlayUI("talk_open", 0.8f);
            hud.ShowTalk(Name, Villagers.HasKey(Villagers.KeyMail) ? DoneLines : Lines, 0f, null);
        }

        /// <summary>His shop: the mail, for two hearts (VillageShopPanel takes the hearts).</summary>
        public void OpenShop()
        {
            var dir = GameDirector.Instance;
            if (leaving || dir == null || dir.villageShop == null) return;
            Sfx.PlayUI("talk_open", 0.8f);
            var offer = new ShopOffer { id = Villagers.KeyMail, displayName = MailName, description = MailText, icon = mailIcon };
            var list = new List<VillageShopPanel.Entry> { new VillageShopPanel.Entry { offer = offer, ware = offer, hearts = HeartPrice, price = HeartPrice } };
            dir.villageShop.Open(Name, "Paid in [heart]. For good.", list);
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            facing = -1;
            Fx.Motes(Center, new Color(1f, 0.35f, 0.25f, 0.9f), 10, 0.4f, 0.8f);
        }

        public override void Tick(float dt)
        {
            t += dt;
            // embers drifting off the hem
            if (Mathf.Repeat(t, 0.7f) < dt) Fx.Motes(pos + new Vector2(Random.Range(-0.3f, 0.3f), 0.1f), new Color(1f, 0.5f, 0.2f, 0.85f), 1, 0.2f, 0.6f);
            // half past twelve: his hour is over, and he goes - in a puff of smoke and embers
            if (!leaving && !VillageClock.Midnight) { leaving = true; gone = 1.2f; Sfx.Play("swirl", pos, 0.7f, 0.7f); Fx.Smoke(Center, 8); }
            if (leaving)
            {
                gone -= dt;
                if (sr != null) { var c = sr.color; c.a = Mathf.Clamp01(gone / 1.2f); sr.color = c; }
                if (gone <= 0f) Despawn();
            }
        }

        public override bool TakeDamage(in DamageInfo d) => false;      // (no blade touches him)
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
    }
}
