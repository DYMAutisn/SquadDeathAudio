// Compile separately from the plugin. Minimal stand-ins, no Unity runtime required.
using System;
namespace UnityEngine
{
    public class Font { }
    public static class Time { public static float unscaledTime; }
    public static class Mathf { public static int Clamp(int x,int a,int b) { return Math.Min(b,Math.Max(a,x)); } }
    public static class Debug { public static void LogWarning(string message) { } }
}
namespace BepInEx.Configuration
{
    public class ConfigEntry<T> { public T Value; }
    public class FakeConfig
    {
        public ConfigEntry<int> Size = new ConfigEntry<int> { Value = 14 };
        public bool TryGetEntry(string section, string key, out ConfigEntry<int> entry)
        {
            entry = section == "Window Appearance" && key == "FontSize" ? Size : null;
            return entry != null;
        }
    }
}
namespace BepInEx
{
    public class PluginInfo { public BaseUnityPlugin Instance; }
    public class BaseUnityPlugin
    {
        public bool isActiveAndEnabled = true;
        public Configuration.FakeConfig Config = new Configuration.FakeConfig();
    }
}
namespace BepInEx.Bootstrap
{
    public static class Chainloader
    {
        public static readonly System.Collections.Generic.Dictionary<string,PluginInfo> PluginInfos = new System.Collections.Generic.Dictionary<string,PluginInfo>();
    }
}
class FakeTranslator : BepInEx.BaseUnityPlugin
{
    public UnityEngine.Font Current;
    public bool Fail;
    private UnityEngine.Font GetChineseFont()
    {
        if (Fail) throw new InvalidOperationException();
        return Current;
    }
}
static class FontChecks
{
    private static int count;
    private static void Check(bool ok, string what) { if (!ok) throw new Exception(what); ++count; }
    static void Main()
    {
        int px;
        var sync = new SquadDeathAudio.TranslatorFont();
        Check(sync.Read(out px) == null && px == 0, "missing plugin");
        var translator = new FakeTranslator();
        var info = new BepInEx.PluginInfo { Instance = translator };
        BepInEx.Bootstrap.Chainloader.PluginInfos.Add("dym.autisn.rf-ingame-translator", info);
        UnityEngine.Time.unscaledTime = 3;
        Check(sync.Read(out px) == null && px == 0, "font not ready");
        translator.Current = new UnityEngine.Font();
        Check(sync.Read(out px) == translator.Current && px == 14, "shared font");
        translator.Current = new UnityEngine.Font();
        translator.Config.Size.Value = 21;
        Check(sync.Read(out px) == translator.Current && px == 21, "live change");
        translator.Config.Size.Value = 90;
        Check(sync.Read(out px) != null && px == 24, "size cap");
        translator.isActiveAndEnabled = false;
        Check(sync.Read(out px) == null && px == 0, "disabled");
        translator.isActiveAndEnabled = true;
        Check(sync.Read(out px) == translator.Current, "re-enabled");
        translator.Fail = true;
        Check(sync.Read(out px) == null && px == 0, "provider failure");
        info.Instance = new BepInEx.BaseUnityPlugin();
        Check(new SquadDeathAudio.TranslatorFont().Read(out px) == null, "incompatible provider");
        Check(SquadDeathAudio.PanelBounds.FitText(20, 200, 30, 120, 24) == 20, "unchanged size");
        Check(SquadDeathAudio.PanelBounds.FitText(24, 123, 30, 240, 22) == 12, "width limit");
        Check(SquadDeathAudio.PanelBounds.FitText(24, 240, 19, 150, 24) == 18, "height limit");
        Console.WriteLine("PASS: " + count + " font checks");
    }
}
