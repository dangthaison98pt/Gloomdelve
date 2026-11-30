using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Gloomdelve
{
    /// <summary>
    /// Vietnamese typing tools that live outside Windows' own (Unikey, EVKey, in Telex) catch some keys before any
    /// program sees them and send a letter with its mark instead: W becomes ư, E pressed again becomes ê, S after a
    /// vowel puts the sharp accent on it. To the game the key was never pressed - Use, Interact, Walk seem dead.
    /// The letter they send still arrives as typed text, though, and says which key made it: ư, ơ, ă are W; â, ê, ô
    /// the doubled A, E, O; đ the doubled D; an accent is its Telex key (sắc S, huyền F, hỏi R, ngã X, nặng J).
    /// That key is pressed for the game, briefly, as if it had come through. Plain letters (the tool letting a key
    /// through) are left alone: those keys already arrived.
    /// </summary>
    public static class TypedLetterKeys
    {
        /// <summary>Frames a key made this way stays down (the tool's own key-up may never come).</summary>
        const int HoldFrames = 3;

        static readonly Dictionary<Key, int> held = new Dictionary<Key, int>();
        static readonly List<Keyboard> hooked = new List<Keyboard>();
        static readonly List<Key> scratch = new List<Key>(), letGo = new List<Key>();

        /// <summary>How many keys were made from typed letters (tests).</summary>
        public static int Made { get; private set; }

        /// <summary>The key a marked letter was typed with (Telex), or None for a letter that needs no help.</summary>
        public static Key KeyFor(char c)
        {
            if (c < 128) return Key.None;
            string d = c.ToString().Normalize(System.Text.NormalizationForm.FormD);
            // an accent is the key just pressed (the letter under it was there already)
            foreach (char m in d)
                switch (m)
                {
                    case '́': return Key.S;     // sắc
                    case '̀': return Key.F;     // huyền
                    case '̉': return Key.R;     // hỏi
                    case '̃': return Key.X;     // ngã
                    case '̣': return Key.J;     // nặng
                }
            foreach (char m in d)
                switch (m)
                {
                    case '̛': case '̆': return Key.W;        // ư ơ (horn), ă (breve)
                    case '̂':                                      // â ê ô: the vowel doubled
                        char b = char.ToLowerInvariant(d[0]);
                        return b == 'a' ? Key.A : b == 'e' ? Key.E : b == 'o' ? Key.O : Key.None;
                }
            if (c == 'đ' || c == 'Đ') return Key.D;
            return Key.None;
        }

        /// <summary>Listens to every keyboard there is, and to any that comes later.</summary>
        public static void Hook()
        {
            foreach (var d in InputSystem.devices) if (d is Keyboard k) Hook(k);
        }

        public static void Hook(Keyboard k)
        {
            if (k == null || hooked.Contains(k)) return;
            hooked.Add(k);
            k.onTextInput += c => OnLetter(k, c);
        }

        public static void Unhook(Keyboard k) { hooked.Remove(k); }

        static void OnLetter(Keyboard k, char c)
        {
            var key = KeyFor(c);
            if (key == Key.None || k[key].isPressed) return;
            held[key] = HoldFrames;
            Made++;
            letGo.Clear();
            Send(k);
        }

        /// <summary>Each frame: a made key is let go after a moment.</summary>
        public static void Tick()
        {
            if (held.Count == 0) return;
            letGo.Clear();
            foreach (var kv in held) letGo.Add(kv.Key);
            for (int i = letGo.Count - 1; i >= 0; i--)
            {
                var key = letGo[i];
                int left = held[key] - 1;
                if (left <= 0) held.Remove(key);
                else { held[key] = left; letGo.RemoveAt(i); }
            }
            if (letGo.Count > 0) foreach (var k in hooked) Send(k);
        }

        /// <summary>The keyboard as it is (the keys really down) with the made ones pressed too, and those let go up.</summary>
        static void Send(Keyboard k)
        {
            if (k == null || !k.added) return;
            scratch.Clear();
            foreach (var kc in k.allKeys) if (kc.isPressed && kc.keyCode != Key.None && !held.ContainsKey(kc.keyCode) && !letGo.Contains(kc.keyCode)) scratch.Add(kc.keyCode);
            foreach (var kv in held) scratch.Add(kv.Key);
            InputSystem.QueueStateEvent(k, new KeyboardState(scratch.ToArray()));
        }
    }
}
