using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SquadDeathAudio
{
    public sealed partial class Plugin
    {
        private const KeyCode DefaultKey = KeyCode.F6;
        private readonly KeyRecorder recorder = new KeyRecorder();

        private static bool Modified()
        {
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ||
                   Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                   Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) ||
                   Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);
        }

        private static bool EditingText()
        {
            EventSystem system = EventSystem.current;
            GameObject obj = system == null ? null : system.currentSelectedGameObject;
            if (obj == null) return false;
            var input = obj.GetComponent<UnityEngine.UI.InputField>();
            if (input != null && input.isFocused) return true;
            var tmp = obj.GetComponent<TMPro.TMP_InputField>();
            return tmp != null && tmp.isFocused;
        }

        private void EndPointerAction()
        {
            if (dragMode != 0) SaveBounds();
            if (ownedControl != 0 && GUIUtility.hotControl == ownedControl) GUIUtility.hotControl = 0;
            dragMode = ownedControl = 0;
            CommitVolume();
        }

        private void CloseMenu()
        {
            if (recorder.Active) recorder.Cancel();
            EndPointerAction();
            if (panel != null) panel.enabled = false;
            recorder.Notice = KeyNotice.None;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            if (recorder.Active) recorder.Cancel();
            if (ownedControl != 0) EndPointerAction();
        }

        private void UpdateShortcut()
        {
            if (!Application.isFocused) return;
            if (recorder.Active)
            {
                KeyCode key = recorder.Take();
                if (key == KeyCode.None) return;
                try
                {
                    menuKey.Value = key;
                    if (!Config.SaveOnConfigSet) Config.Save();
                    RefreshKeyLabel();
                    recorder.Notice = KeyNotice.None;
                }
                catch (Exception e)
                {
                    recorder.Notice = KeyNotice.SaveFailed;
                    Logger.LogWarning(e);
                }
                return; // Never close the window in the frame that applies a binding.
            }
            if (!Input.GetKeyDown(menuKey.Value) || Modified() || EditingText()) return;
            if (panel.enabled) CloseMenu(); else { RefreshKeyLabel(); panel.enabled = true; }
        }

        private void CaptureShortcut(Event e)
        {
            if (!recorder.Active || e.type != EventType.KeyDown || !Application.isFocused) return;
            recorder.Capture(e.keyCode, e.control || e.alt || e.command || e.shift || Modified());
            e.Use();
        }

        private string keyLabel, windowTitle;
        private void RefreshKeyLabel()
        {
            keyLabel = ui.Hotkey + menuKey.Value;
            windowTitle = "SDR (" + menuKey.Value + ")";
        }

        private void DrawShortcut()
        {
            string text = keyLabel;
            switch (recorder.Notice)
            {
                case KeyNotice.Listen: text = ui.Listen; break;
                case KeyNotice.Invalid: text = ui.Invalid; break;
                case KeyNotice.SaveFailed: text = ui.SaveFailed; break;
            }
            DrawText(Box(17, 273, 188, 29), text, label);
            if (Button(209, 273, 119, recorder.Active ? ui.Cancel : ui.SetKey))
            {
                GUI.FocusControl(null);
                if (recorder.Active) recorder.Cancel(); else recorder.Begin();
            }
            if (Button(332, 273, 119, ui.Reset))
            {
                recorder.Begin();
                recorder.Capture(DefaultKey, false);
            }
        }
    }
}
