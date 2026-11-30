using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Gloomdelve
{
    /// <summary>
    /// Settings > Keys: the controls list. One row per action (KeyBindings.Slots) with its key and its gamepad
    /// button. Choosing a row waits for a keyboard key or a mouse button and gives it to that action; one already in
    /// use swaps with it. Esc cancels. While it waits the mouse clicks nothing on the screen (a click is the answer).
    /// Only the keyboard and mouse can be changed: the gamepad column is there to be read.
    /// Shared by the main menu and the pause menu.
    /// </summary>
    public class KeyBindPanel : MonoBehaviour
    {
        [Tooltip("One per KeyBindings.Slots entry, same order.")] public Button[] rows;
        [Tooltip("The key shown on the right of each row.")] public TMPro.TMP_Text[] keyTexts;
        public Button resetButton, back;
        public TMPro.TMP_Text hint;

        public Action onBack;

        const string DefaultHint = "Choose an action, then press the new key or mouse button.   Esc cancels.\nGamepad buttons cannot be changed.";

        enum State { Idle, WaitRelease, Listen, Settle, Done }
        State state;
        int row = -1;

        public Selectable First => rows != null && rows.Length > 0 ? rows[0] : back;
        public bool Listening => state == State.WaitRelease || state == State.Listen;

        void Awake()
        {
            // the words in the key column ("press a key...") stay on one line, smaller if they must, inside their row
            foreach (var t in keyTexts)
                if (t != null) { t.textWrappingMode = TMPro.TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMax = t.fontSize; t.fontSizeMin = 12f; }
            for (int i = 0; i < rows.Length; i++)
            {
                int n = i;
                UIUtil.Wire(rows[i], () => Begin(n));
            }
            UIUtil.Wire(resetButton, () => { Finish(); KeyBindings.ResetAll(); Refresh(); Say("All keys are back to default."); });
            UIUtil.Wire(back, () => onBack?.Invoke());
        }

        void OnEnable()
        {
            state = State.Idle; row = -1;
            Say(DefaultHint);
            Refresh();
        }

        void OnDisable() { Finish(); }

        void Say(string s) { if (hint != null) hint.text = s; }

        void Refresh()
        {
            for (int i = 0; i < keyTexts.Length && i < KeyBindings.Slots.Length; i++)
                keyTexts[i].text = i == row && Listening ? "press a key..." : "[" + KeyBindings.Slots[i].token + "]";
        }

        /// <summary>Start waiting for a key for this row.</summary>
        public void Begin(int index)
        {
            if (index < 0 || index >= KeyBindings.Slots.Length) return;
            row = index;
            state = State.WaitRelease;          // the Enter / click that chose the row must be let go first
            KeyBindings.Busy = true;
            Clicks(false);
            Say("Press the new key or mouse button for  " + KeyBindings.Slots[index].title.ToUpperInvariant() + ".   Esc cancels.");
            Refresh();
        }

        void Finish()
        {
            if (state == State.Idle && !KeyBindings.Busy) return;
            state = State.Idle;
            KeyBindings.Busy = false;
            Clicks(true);
        }

        /// <summary>The screen's own answer to the keys and the mouse: off while a key or button is awaited (a click
        /// there must not also press the button under the pointer), on again after.</summary>
        static void Clicks(bool on)
        {
            var es = EventSystem.current;
            if (es == null) return;
            es.sendNavigationEvents = on;
            var module = es.currentInputModule != null ? es.currentInputModule : es.GetComponent<BaseInputModule>();
            if (module != null) module.enabled = on;
        }

        /// <summary>A key or mouse button is down (the one that chose the row, or the one just given).</summary>
        static bool AnyHeld()
        {
            var kb = Keyboard.current; var m = Mouse.current;
            if (kb != null && kb.anyKey.isPressed) return true;
            if (m != null) foreach (var b in KeyBindings.MouseButtons) if (m.TryGetChildControl(b) is UnityEngine.InputSystem.Controls.ButtonControl c && c.isPressed) return true;
            return false;
        }

        void Update()
        {
            if (state == State.Idle) return;
            var kb = Keyboard.current;
            bool held = AnyHeld();
            switch (state)
            {
                case State.WaitRelease:
                    if (!held) state = State.Listen;
                    break;
                case State.Listen:
                    var gp = Gamepad.current;
                    if (kb == null || kb.escapeKey.wasPressedThisFrame || InputDeviceTracker.PadBackPressed)
                    {
                        Say(DefaultHint);
                        state = State.Settle;
                        Refresh();
                        break;
                    }
                    string chosen = null;
                    foreach (var k in kb.allKeys) if (k != null && k.wasPressedThisFrame) { chosen = k.name; break; }
                    var mouse = Mouse.current;
                    if (chosen == null && mouse != null)
                        foreach (var b in KeyBindings.MouseButtons)
                            if (mouse.TryGetChildControl(b) is UnityEngine.InputSystem.Controls.ButtonControl mb && mb.wasPressedThisFrame) { chosen = KeyBindings.MousePrefix + b; break; }
                    if (chosen == null) break;
                    var slot = KeyBindings.Slots[row];
                    if (!KeyBindings.Allowed(chosen)) { Say("That key cannot be used. Press another one.   Esc cancels."); break; }
                    var swapped = KeyBindings.Assign(slot.id, chosen);
                    Sfx.PlayUI("menu_select");
                    Say(swapped != null
                        ? slot.title + " is now " + KeyBindings.Label(chosen) + ".   " + swapped.title + " took the old key: " + KeyBindings.Label(KeyBindings.KeyOf(swapped.id)) + "."
                        : slot.title + " is now " + KeyBindings.Label(chosen) + ".");
                    state = State.Settle;
                    Refresh();
                    break;
                case State.Settle:          // until the key is let go, so it does not also move the selection or pause
                    if (!held) state = State.Done;
                    break;
                case State.Done:
                    int r = row;
                    Finish();
                    if (r >= 0 && r < rows.Length) UIUtil.Select(rows[r]);
                    break;
            }
        }
    }
}
