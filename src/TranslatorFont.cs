using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using UnityEngine;

namespace SquadDeathAudio
{
    // Optional RFGT 3.x integration. Do not reference its assembly or own its Font.
    internal sealed class TranslatorFont
    {
        private const string Guid = "dym.autisn.rf-ingame-translator";
        private BaseUnityPlugin source;
        private Func<Font> getFont;
        private ConfigEntry<int> size;
        private float retryAt;
        private bool failed;

        internal Font Read(out int pixels)
        {
            pixels = 0;
            if (failed) return null;
            try
            {
                if (source == null)
                {
                    if (Time.unscaledTime < retryAt) return null;
                    retryAt = Time.unscaledTime + 2f;
                    PluginInfo info;
                    if (!Chainloader.PluginInfos.TryGetValue(Guid, out info) || info.Instance == null) return null;
                    var instance = info.Instance;
                    // The same cached getter used by RFGT's IMGUI window. On a font change
                    // RFGT rebuilds the cached object; never keep using the destroyed one.
                    var method = instance.GetType().GetMethod("GetChineseFont",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                        null, Type.EmptyTypes, null);
                    if (method == null || method.ReturnType != typeof(Font))
                    {
                        failed = true;
                        return null;
                    }
                    getFont = (Func<Font>)Delegate.CreateDelegate(typeof(Func<Font>), instance, method);
                    instance.Config.TryGetEntry("Window Appearance", "FontSize", out size);
                    source = instance;
                }
                if (!source.isActiveAndEnabled) return null;
                Font result = getFont();
                if (result == null) return null;
                if (size != null) pixels = Mathf.Clamp(size.Value, 12, 24);
                return result;
            }
            catch (Exception ex)
            {
                failed = true;
                Debug.LogWarning("[SDR] RFGT font unavailable: " + ex.GetType().Name);
                return null;
            }
        }
    }
}
