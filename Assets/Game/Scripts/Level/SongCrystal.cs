using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The singing crystals of the Shardlight Geode: eight in a row in a room of their own (template tag "song", the
    /// first level of the Geode in each run). Each keeps one note; together, left to right, they keep a tune of eight
    /// (drawn by the level's seed from the ocarina's eight holes). Struck, a crystal rings its note; now and then the
    /// row hums the whole tune, one crystal after the next - that is how the tune is learnt.
    /// Played back on an instrument the player carries (the Blue Ocarina: the crystals offer it), the eighth note
    /// ends the playing and the crystals answer one by one: green where the note was right, red where it was wrong.
    /// All right: they burst, and give - the first time ever, a heart that stays for good (Villagers.KeyCrystalHeart);
    /// after that, two gems. Not all right: they blink and go back to blue, to be tried again.
    /// The leftmost crystal of the row leads it: it finds the others, keeps the tune and listens to the ocarina.
    /// </summary>
    public class SongCrystal : Entity, IInteractable
    {
        [Tooltip("The heart that stays for good, as it lies on the floor (not an ordinary heart's picture).")] public Sprite lastingHeart;
        [Tooltip("The colour a crystal rests in, and the colours of its answer.")]
        public Color rest = new Color(0.55f, 0.8f, 1f), right = new Color(0.45f, 1f, 0.5f), wrong = new Color(1f, 0.35f, 0.35f);

        /// <summary>Its note: semitones above C5, as the ocarina plays it (OcarinaScreen.NotePlayed).</summary>
        public int Note { get; private set; }
        /// <summary>The leading crystal of its row (itself for the leader).</summary>
        public SongCrystal Leader { get; private set; }
        public int Index { get; private set; } = -1;

        static readonly int[] Holes = { 0, 2, 4, 5, 7, 9, 11, 12 };      // the ocarina's eight notes (OcarinaScreen.Scale)
        const float HumEvery = 9f, HumStep = 0.45f, AnswerStep = 0.32f;

        // the leader's
        readonly List<SongCrystal> row = new List<SongCrystal>();
        readonly List<int> heard = new List<int>();
        enum State { Listening, Answering, Blinking, Bursting, Done }
        State state;
        float stateT, humT = 3f, glow;
        int humAt = -1;
        bool[] marks;
        Color shown;

        /// <summary>The leader's view (tests): the notes heard so far, the state, the row.</summary>
        public int Heard => heard.Count;
        /// <summary>What the row is doing (tests).</summary>
        public string Doing => state.ToString();
        public bool Busy => state == State.Answering || state == State.Blinking || state == State.Bursting;
        public bool Gone => state == State.Done;
        public IReadOnlyList<SongCrystal> Row => row;
        public int[] Tune { get { var t = new int[row.Count]; for (int i = 0; i < row.Count; i++) t[i] = row[i].Note; return t; } }

        /// <summary>The first time the tune is played right a heart comes out; after that, gems.</summary>
        public static bool HeartGiven => Villagers.HasKey(Villagers.KeyCrystalHeart);

        public override void OnSpawn()
        {
            base.OnSpawn();
            shown = rest;
            OcarinaScreen.NotePlayed += OnNote;
            OcarinaScreen.Closed += OnOcarinaClosed;
        }

        protected override void OnDespawn()
        {
            OcarinaScreen.NotePlayed -= OnNote;
            OcarinaScreen.Closed -= OnOcarinaClosed;
            base.OnDespawn();
        }

        /// <summary>The row is found once all its crystals are in the world: the leftmost leads, notes by the level's seed.</summary>
        void FindRow()
        {
            if (Leader != null || World == null) return;
            var all = new List<SongCrystal>();
            foreach (var e in World.EntitiesAndNew)
                if (e is SongCrystal s && !s.Dead && Mathf.Abs(s.pos.y - pos.y) < 0.5f && Mathf.Abs(s.pos.x - pos.x) < 10f) all.Add(s);
            all.Sort((a, b) => a.pos.x.CompareTo(b.pos.x));
            if (all.Count == 0) return;
            var lead = all[0];
            var rng = new Rng(Rng.Hash(World.Level != null ? World.Level.seed : 1, Mathf.FloorToInt(lead.pos.x) * 31 + Mathf.FloorToInt(lead.pos.y), 4409));
            int hole = rng.Range(0, 5);
            for (int i = 0; i < all.Count; i++)
            {
                var s = all[i];
                s.Leader = lead; s.Index = i;
                // a walk over the eight holes, never more than three apart, never the same twice running
                if (i > 0) { int step; do { step = rng.Range(-3, 4); } while (step == 0 || hole + step < 0 || hole + step > 7); hole += step; }
                s.Note = Holes[hole];
            }
            lead.row.Clear(); lead.row.AddRange(all);
            lead.marks = new bool[all.Count];
        }

        /// <summary>Struck with the blade: it rings its note (and that is all a blow does to it).</summary>
        public override bool TakeDamage(in DamageInfo d)
        {
            FindRow();
            if (Leader == null || Leader.Busy || Leader.Gone) return false;
            Ring(0.8f);
            return false;
        }
        public override void OnWhipped(PlayerController p, int damage, int dir) { TakeDamage(default); }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }

        void Ring(float vol)
        {
            Sfx.Play("crystal_ring", Center, vol, Mathf.Pow(2f, (Note - 7) / 12f));      // (crystal_ring is G6: its note an octave and more above the ocarina's)
            glow = 1f;
        }

        // -------------------------------------------------------------------------------- the ocarina, near the row

        bool PlayerNear()
        {
            var p = World != null ? World.Player : null;
            if (p == null || row.Count == 0) return false;
            float cx = (row[0].pos.x + row[row.Count - 1].pos.x) * 0.5f;
            return Mathf.Abs(p.pos.x - cx) < 7f && Mathf.Abs(p.pos.y - pos.y) < 4f;
        }

        public static bool HasInstrument => Villagers.HasKey(Villagers.KeyOcarina);

        public string GetPrompt(PlayerController p)
        {
            FindRow();
            if (Leader == null || Leader.Busy || Leader.Gone) return null;
            return HasInstrument ? "[enter]  Play the Blue Ocarina to the crystals" : "The crystals hum a tune. An instrument could answer them.";
        }

        public void Interact(PlayerController p)
        {
            var dir = GameDirector.Instance;
            if (!HasInstrument || dir == null || dir.ocarina == null || Leader == null || Leader.Busy || Leader.Gone) return;
            Leader.heard.Clear();
            dir.ocarina.Open();
        }

        void OnOcarinaClosed() { if (Leader == this && state == State.Listening) heard.Clear(); }

        void OnNote(int semis)
        {
            if (Leader != this || state != State.Listening || !PlayerNear()) return;
            heard.Add(semis);
            if (heard.Count < row.Count) return;
            // the eighth note: the crystals answer, and the playing ends (marked first: putting the ocarina away
            // forgets what was heard)
            for (int i = 0; i < row.Count; i++) marks[i] = heard[i] == row[i].Note;
            heard.Clear();
            Go(State.Answering);
            var dir = GameDirector.Instance;
            if (dir != null && dir.ocarina != null && dir.ocarina.IsOpen) dir.ocarina.Close();
        }

        void Go(State s) { state = s; stateT = 0f; }

        // -------------------------------------------------------------------------------- each frame

        public override void Tick(float dt)
        {
            FindRow();
            glow = Mathf.MoveTowards(glow, 0f, dt * 1.6f);
            if (Leader == this) Lead(dt);
            if (sr != null && state != State.Done)
            {
                var c = Color.Lerp(shown, Color.white, glow * 0.5f);
                sr.color = c;
            }
        }

        void Lead(float dt)
        {
            stateT += dt;
            switch (state)
            {
                case State.Listening:
                    // now and then the row hums its tune, crystal by crystal (only with the player about to hear it)
                    humT -= dt;
                    if (humAt < 0 && humT <= 0f && PlayerNear() && (GameDirector.Instance == null || GameDirector.Instance.ocarina == null || !GameDirector.Instance.ocarina.IsOpen)) { humAt = 0; humT = HumStep; }
                    if (humAt >= 0 && humT <= 0f)
                    {
                        row[humAt].Ring(0.45f);
                        humAt++; humT = HumStep;
                        if (humAt >= row.Count) { humAt = -1; humT = HumEvery; }
                    }
                    break;
                case State.Answering:
                    // one by one: green where it was right, red where it was wrong
                    for (int i = 0; i < row.Count; i++)
                    {
                        float at = 0.4f + i * AnswerStep;
                        if (stateT >= at && stateT - dt < at)
                        {
                            row[i].shown = marks[i] ? right : wrong;
                            row[i].glow = 1f;
                            Sfx.Play(marks[i] ? "crystal_ring" : "error", row[i].Center, marks[i] ? 0.7f : 0.45f, marks[i] ? Mathf.Pow(2f, (row[i].Note - 7) / 12f) : 1f);
                        }
                    }
                    if (stateT >= 0.4f + row.Count * AnswerStep + 0.5f)
                    {
                        bool all = true; foreach (var m in marks) all &= m;
                        Go(all ? State.Bursting : State.Blinking);
                    }
                    break;
                case State.Blinking:
                    // not all right: the answer blinks, and the row goes back to its blue
                    for (int i = 0; i < row.Count; i++) row[i].shown = Mathf.Repeat(stateT, 0.3f) < 0.15f ? (marks[i] ? right : wrong) : rest;
                    if (stateT >= 1.5f) { foreach (var c in row) c.shown = rest; humT = 3f; Go(State.Listening); }
                    break;
                case State.Bursting:
                    // all right: they burst, one after the next, and leave their gift
                    for (int i = 0; i < row.Count; i++)
                    {
                        float at = i * 0.08f;
                        if (stateT >= at && stateT - dt < at)
                        {
                            var c = row[i];
                            Sfx.Play(i == 0 ? "crystal_split" : "shatter", c.Center, 0.8f, 1f + i * 0.04f);
                            Fx.Debris(c.Center, right, 10);
                            Fx.Sparks(c.Center, right, 10, 5f);
                            if (c.sr != null) c.sr.enabled = false;
                        }
                    }
                    if (stateT >= row.Count * 0.08f + 0.3f)
                    {
                        Give();
                        foreach (var c in row) c.state = State.Done;
                        foreach (var c in row) if (c != this) c.Despawn();
                        state = State.Done;
                        Despawn();
                    }
                    break;
            }
        }

        /// <summary>The gift, where the row stood: a heart for good the first time; two gems after that.</summary>
        void Give()
        {
            var w = World;
            if (w == null) return;
            Vector2 mid = new Vector2((row[0].pos.x + row[row.Count - 1].pos.x) * 0.5f, pos.y + 0.3f);
            LevelLighting.Flash(mid, right, 5f, 1f, 0.6f);
            Sfx.Play("idol", mid, 0.8f);
            if (!HeartGiven)
            {
                var h = w.SpawnById("heartvessel", mid);
                if (h is Pickup pk) { pk.MakeLasting(Villagers.KeyCrystalHeart, lastingHeart); h.vel = new Vector2(0f, 6f); }
            }
            else
                for (int k = 0; k < 2; k++)
                {
                    var g = w.SpawnById("gem", mid + new Vector2(k == 0 ? -0.4f : 0.4f, 0f));
                    if (g != null) g.vel = new Vector2(k == 0 ? -2f : 2f, 6f);
                }
        }
    }
}
