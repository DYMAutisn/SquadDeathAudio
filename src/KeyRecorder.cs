using UnityEngine;

namespace SquadDeathAudio
{
    // No Unity input calls here: key capture and cancellation can be tested outside the game.
    internal sealed class KeyRecorder
    {
        public bool Active { get; private set; }
        public KeyCode Pending { get; private set; }
        public KeyNotice Notice;

        public static bool Allowed(KeyCode key)
        {
            if ((key >= KeyCode.A && key <= KeyCode.Z) ||
                (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) ||
                (key >= KeyCode.Keypad0 && key <= KeyCode.Keypad9) ||
                (key >= KeyCode.F1 && key <= KeyCode.F15)) return true;
            switch (key)
            {
                case KeyCode.Tab: case KeyCode.Space: case KeyCode.BackQuote:
                case KeyCode.Minus: case KeyCode.Equals: case KeyCode.LeftBracket:
                case KeyCode.RightBracket: case KeyCode.Backslash: case KeyCode.Semicolon:
                case KeyCode.Quote: case KeyCode.Comma: case KeyCode.Period: case KeyCode.Slash:
                    return true;
                default: return false;
            }
        }

        public void Begin()
        {
            Active = true;
            Pending = KeyCode.None;
            Notice = KeyNotice.Listen;
        }

        public void Cancel()
        {
            Active = false;
            Pending = KeyCode.None;
            Notice = KeyNotice.None;
        }

        public void Capture(KeyCode key, bool modified)
        {
            if (!Active || Pending != KeyCode.None || key == KeyCode.None) return;
            if (key == KeyCode.Escape) { Cancel(); return; }
            if (modified || !Allowed(key))
            {
                Notice = KeyNotice.Invalid;
                return;
            }
            Pending = key;
        }

        public KeyCode Take()
        {
            KeyCode key = Pending;
            if (key != KeyCode.None) { Active = false; Pending = KeyCode.None; }
            return key;
        }
    }
}
