using System.Collections.Generic;
using UnityEngine;
using BepInEx.Configuration;

namespace SquadDeathAudio
{
    internal sealed class SdrPanel : MonoBehaviour
    {
        internal Plugin Owner;
        private void OnGUI() { if (Owner != null) Owner.DrawPanel(); }
    }

    public sealed partial class Plugin
    {
        private SdrPanel panel;
        private readonly TranslatorFont translatorFont = new TranslatorFont();
        private Font ownedFallback, activeFont;
        private int fontFrame = -1, translatorSize, measuredWidth, measuredHeight;
        private readonly Dictionary<string, int> fittedSizes = new Dictionary<string, int>();
        private readonly GUIContent measurement = new GUIContent();
        private GUIStyle label, centered, right, muted;
        private static readonly Color Background = new Color32(235, 235, 235, 255);
        private static readonly Color Control = new Color32(192, 192, 192, 255);
        private static readonly Color Hover = new Color32(174, 174, 174, 255);
        private static readonly Color Line = new Color32(96, 96, 96, 255);
        private ConfigEntry<string> savedBounds;
        private PanelBounds bounds, origin;
        private Vector2 dragStart;
        private int dragMode, ownedControl, liveVolume;
        private string percent;
        private float sx, sy;

        private void SetupStyles(Font font)
        {
            label = new GUIStyle { font = font, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip, richText = false };
            label.normal.textColor = Color.black;
            centered = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            right = new GUIStyle(label) { alignment = TextAnchor.MiddleRight };
            muted = new GUIStyle(centered);
            muted.normal.textColor = Line;
        }

        private void UpdateFonts()
        {
            // IMGUI can call us several times per frame (Layout, input and Repaint).
            if (fontFrame != Time.frameCount || activeFont == null)
            {
                fontFrame = Time.frameCount;
                Font current = translatorFont.Read(out translatorSize);
                if (current == null)
                {
                    if (ownedFallback == null)
                        ownedFallback = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Noto Sans CJK SC", "Arial" }, 14);
                    current = ownedFallback;
                }
                if (label == null || !ReferenceEquals(activeFont, current))
                {
                    activeFont = current;
                    SetupStyles(current);
                    fittedSizes.Clear();
                }
            }
            int size = translatorSize > 0 ? translatorSize : Mathf.Clamp(Mathf.RoundToInt(14 * Mathf.Min(sx, sy)), 12, 28);
            if (label.fontSize != size || measuredWidth != bounds.Width || measuredHeight != bounds.Height)
            {
                label.fontSize = centered.fontSize = right.fontSize = muted.fontSize = size;
                measuredWidth = bounds.Width;
                measuredHeight = bounds.Height;
                fittedSizes.Clear();
            }
        }

        private void DrawText(Rect area, string text, GUIStyle style)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text)) return;
            int original = style.fontSize;
            int chosen;
            if (!fittedSizes.TryGetValue(text, out chosen))
            {
                measurement.text = text;
                Vector2 measured = style.CalcSize(measurement);
                chosen = PanelBounds.FitText(original, area.width, area.height, measured.x, measured.y);
                // Bound memory even when browsing a large playlist.
                if (fittedSizes.Count >= 96) fittedSizes.Clear();
                fittedSizes[text] = chosen;
            }
            if (chosen != original) style.fontSize = chosen;
            try { GUI.Label(area, text, style); }
            finally { if (chosen != original) style.fontSize = original; }
        }

        private Rect Box(float x, float y, float w, float h)
        {
            return new Rect(Mathf.Round(x * sx), Mathf.Round(y * sy), Mathf.Round(w * sx), Mathf.Round(h * sy));
        }

        private static void Fill(Rect r, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private bool Button(float x, float y, float w, string text, bool available = true, float height = 29)
        {
            Rect r = Box(x, y, w, height);
            bool hover = available && r.Contains(Event.current.mousePosition);
            Fill(r, hover ? Hover : Control);
            DrawText(r, text, available ? centered : muted);
            return available && GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        private void CommitVolume()
        {
            if (volume != null && volume.Value != liveVolume) volume.Value = liveVolume;
        }

        private void DrawVolume()
        {
            DrawText(Box(17, 114, 90, 30), ui.Volume, label);
            Rect r = Box(107, 114, 288, 30);
            int id = GUIUtility.GetControlID(FocusType.Passive, r);
            Event e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition))
                ownedControl = GUIUtility.hotControl = id;
            if (GUIUtility.hotControl == id)
            {
                if (e.type == EventType.MouseDown || e.type == EventType.MouseDrag)
                {
                    int next = Mathf.Clamp(Mathf.RoundToInt((e.mousePosition.x - r.x) * 100 / r.width), 0, 100);
                    if (next != liveVolume)
                    {
                        liveVolume = next;
                        percent = next + "%";
                        foreach (Voice v in voices) v.Source.volume = next / 100f;
                    }
                    e.Use();
                }
                else if (e.rawType == EventType.MouseUp)
                {
                    ownedControl = GUIUtility.hotControl = 0;
                    CommitVolume();
                    e.Use();
                }
            }
            Fill(Box(107, 127, 288, 4), Control);
            Fill(Box(107, 127, 288 * liveVolume / 100f, 4), Line);
            Fill(Box(102 + 288 * liveVolume / 100f, 120, 10, 18), Color.black);
            DrawText(Box(400, 114, 51, 30), percent, right);
        }

        private void SaveBounds()
        {
            if (bounds.Width > 0) savedBounds.Value = bounds.ToString();
        }

        private void HandleWindow(int sw, int sh)
        {
            Event e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            if (e.type == EventType.MouseDown && e.button == 0 && GUIUtility.hotControl == 0)
            {
                float x = e.mousePosition.x - bounds.X, y = e.mousePosition.y - bounds.Y;
                if (x < 0 || x >= bounds.Width || y < 0 || y >= bounds.Height) return;
                int edge = 0;
                if (x < 6) edge |= PanelBounds.Left;
                if (x >= bounds.Width - 6) edge |= PanelBounds.Right;
                if (y < 5) edge |= PanelBounds.Top;
                if (y >= bounds.Height - 6) edge |= PanelBounds.Bottom;
                if (x >= bounds.Width - 17 && y >= bounds.Height - 17) edge = PanelBounds.Right | PanelBounds.Bottom;
                if (edge == 0 && y < 29 * bounds.Height / PanelBounds.BaseHeight && x < 392 * bounds.Width / PanelBounds.BaseWidth)
                    edge = PanelBounds.Move;
                if (edge == 0) return;
                dragMode = edge;
                origin = bounds;
                dragStart = e.mousePosition;
                ownedControl = GUIUtility.hotControl = id;
                e.Use();
            }
            if (dragMode == 0 || GUIUtility.hotControl != id) return;
            if (e.type == EventType.MouseDrag)
            {
                Vector2 delta = e.mousePosition - dragStart;
                bounds = origin.Drag(dragMode, Mathf.RoundToInt(delta.x), Mathf.RoundToInt(delta.y), sw, sh);
                e.Use();
            }
            else if (e.rawType == EventType.MouseUp)
            {
                dragMode = ownedControl = GUIUtility.hotControl = 0;
                SaveBounds();
                e.Use();
            }
        }

        internal void DrawPanel()
        {
            Event e = Event.current;
            CaptureShortcut(e);
            int sw = Screen.width, sh = Screen.height;
            if (sw <= 0 || sh <= 0) return;
            bounds = bounds.Width == 0 ? PanelBounds.Load(savedBounds.Value, sw, sh) : bounds.Fit(sw, sh);
            HandleWindow(sw, sh);
            sx = bounds.Width / (float)PanelBounds.BaseWidth;
            sy = bounds.Height / (float)PanelBounds.BaseHeight;
            UpdateFonts();
            Rect rect = new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height);
            int depth = GUI.depth;
            Color color = GUI.color, content = GUI.contentColor;
            GUI.depth = -9000;
            GUI.color = GUI.contentColor = Color.white;
            GUI.BeginGroup(rect);
            try { DrawControls(); }
            finally
            {
                GUI.EndGroup();
                GUI.color = color;
                GUI.contentColor = content;
                GUI.depth = depth;
            }
            if (rect.Contains(e.mousePosition) && (e.isMouse || e.type == EventType.ScrollWheel)) e.Use();
        }

        private void DrawControls()
        {
            Fill(new Rect(0, 0, bounds.Width, bounds.Height), Background);
            DrawText(Box(75, 1, 318, 27), windowTitle, centered);
            if (Button(397, 6, 54, ui.Close, true, 21)) CloseMenu();
            if (Button(17, 31, 434, ui.Language, true, 26))
            {
                language.Value = ui.English ? "中文" : "EN";
                if (!Config.SaveOnConfigSet) Config.Save();
                RefreshLanguage();
            }
            if (Button(17, 61, 142, enabledMod.Value ? ui.On : ui.Off, true, 26))
            {
                enabledMod.Value = !enabledMod.Value;
                if (!enabledMod.Value) StopPlayback();
            }
            if (Button(163, 61, 142, overlap.Value ? ui.Single : ui.SingleSelected, true, 26)) overlap.Value = false;
            if (Button(309, 61, 142, overlap.Value ? ui.MixSelected : ui.Mix, true, 26)) overlap.Value = true;
            DrawText(Box(17, 89, 434, 24), overlap.Value ? ui.MixHint : ui.SingleHint, label);
            DrawVolume();
            DrawText(Box(17, 148, 321, 29), trackLabel ?? ui.BuiltIn, label);
            if (Button(345, 148, 106, ui.Rescan)) Rescan();
            DrawText(Box(17, 178, 434, 25), status, label);
            if (Button(17, 205, 106, ui.Previous, files.Length > 1)) SelectTrack((selected + files.Length - 1) % files.Length);
            if (Button(127, 205, 106, ui.Next, files.Length > 1)) SelectTrack((selected + 1) % files.Length);
            if (Button(237, 205, 105, ui.Preview, enabledMod.Value && clip != null)) Play();
            if (Button(346, 205, 105, ui.Stop)) StopPlayback();
            DrawText(Box(17, 237, 434, 30), ui.Folder, label);
            DrawShortcut();
            for (int i = 0; i < 3; ++i)
                Fill(new Rect(bounds.Width - 13 + 4 * i, bounds.Height - 5 - 4 * i, 2, 2 + 4 * i), Line);
        }
    }
}
