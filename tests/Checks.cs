using System;
using System.IO;
using UnityEngine;
using SquadDeathAudio;

static class Checks
{
    static int count;
    static void Check(bool result, string name)
    {
        if (!result) throw new Exception("Failed: " + name);
        ++count;
    }
    static bool Rejects(string folder, string name)
    {
        try { Tracks.LocalUri(folder, name); return false; }
        catch (IOException) { return true; }
        catch (ArgumentException) { return true; }
    }
    static void Main()
    {
        var zh = new PanelText("中文", 8);
        var en = new PanelText("EN", 8);
        Check(!zh.English && en.English && new PanelText("English", 8).English, "language selection");
        Check(!new PanelText("unknown", 8).English, "language fallback");
        Check(zh.Language.EndsWith("中文") && en.Language.EndsWith("EN"), "bilingual selector");
        Check(zh.SingleHint == "适合长音频，播放期间忽略新请求。" && zh.MixHint == "独立叠播放，最多8路，不打断现有。", "Chinese hints");
        Check(new PanelText("EN", 12).MixHint.Contains("12"), "custom voice count");
        Check(zh.Describe(AudioStatus.Ready, 147) == "已就绪   2:27" && en.Describe(AudioStatus.Ready, 147) == "Ready   2:27", "duration retained");
        foreach (AudioStatus stage in Enum.GetValues(typeof(AudioStatus)))
            Check(zh.Describe(stage, 0) != en.Describe(stage, 0), "localized status: " + stage);
        bool complete = true;
        foreach (var field in typeof(PanelText).GetFields())
        {
            if (field.FieldType != typeof(string)) continue;
            string cn = (string)field.GetValue(zh), english = (string)field.GetValue(en);
            if (string.IsNullOrWhiteSpace(cn) || string.IsNullOrWhiteSpace(english) || cn == english) complete = false;
            if (field.Name != "Language" && System.Text.RegularExpressions.Regex.IsMatch(english, "[一-鿿]")) complete = false;
        }
        Check(complete, "all panel strings localized");
        var keys = new KeyRecorder();
        keys.Begin(); Check(keys.Notice == KeyNotice.Listen, "recording prompt");
        keys.Capture(KeyCode.J, true); Check(keys.Notice == KeyNotice.Invalid, "invalid prompt");
        keys.Cancel(); Check(keys.Notice == KeyNotice.None, "clear prompt");
        PanelBounds box = PanelBounds.Load("", 1000, 800);
        Check(box.X == 266 && box.Y == 240, "default center");
        Check(PanelBounds.Load("bad input", 1000, 800).ToString() == box.ToString(), "bad bounds");
        PanelBounds moved = box.Drag(PanelBounds.Move, 30, -10, 1000, 800);
        Check(moved.X == 296 && moved.Y == 230 && moved.Width == 468, "move");
        Check(PanelBounds.Load(moved.ToString(), 1000, 800).ToString() == moved.ToString(), "restore");
        moved = box.Drag(PanelBounds.Move, -3000, 3000, 1000, 800);
        Check(moved.X == 0 && moved.Y == 480, "constrain position");
        var big = box.Drag(PanelBounds.Bottom | PanelBounds.Right, 2000, 2000, 1000, 800);
        Check(big.X == 266 && big.Y == 240 && big.Width == 734 && big.Height == 560, "right bottom");
        var small = box.Drag(PanelBounds.Top | PanelBounds.Left, 2000, 2000, 1000, 800);
        Check(small.X == 334 && small.Y == 280 && small.Width == 400 && small.Height == 280, "left top");
        var resized = big.Fit(640, 480);
        Check(resized.X == 0 && resized.Y == 0 && resized.Width == 640 && resized.Height == 480, "resolution change");
        Check(small.Fit(300, 200).ToString() == "0,0,300,200", "tiny screen");
        object squad = new object();
        Check(Trigger.Matches(squad, squad, false, false), "squad death");
        Check(!Trigger.Matches(null, null, false, false), "no squad");
        Check(!Trigger.Matches(squad, new object(), false, false), "other squad");
        Check(!Trigger.Matches(null, squad, false, false), "no current squad");
        Check(!Trigger.Matches(squad, squad, true, false), "self");
        Check(!Trigger.Matches(squad, squad, false, true), "silent");
        Check(Trigger.Accept(false, 0, 0, 8), "idle");
        Check(!Trigger.Accept(false, 1, 0, 8), "playing");
        Check(!Trigger.Accept(false, 0, 1, 8), "loading");
        Check(Trigger.Accept(true, 1, 0, 8), "overlap");
        Check(!Trigger.Accept(true, 8, 0, 8), "max");
        Check(!Trigger.Accept(true, 0, 8, 8), "loading max");
        Check(!Trigger.Accept(false, 3, 0, 8), "turned off while overlapping");
        var r = new KeyRecorder();
        Check(KeyRecorder.Allowed(KeyCode.F6) && KeyRecorder.Allowed(KeyCode.Keypad0), "allowed");
        Check(!KeyRecorder.Allowed(KeyCode.None) && !KeyRecorder.Allowed(KeyCode.Escape), "invalid");
        r.Begin(); r.Capture(KeyCode.LeftControl, true); r.Capture(KeyCode.J, true);
        Check(r.Active && r.Take() == KeyCode.None, "modified");
        r.Capture(KeyCode.F10, false); r.Capture(KeyCode.F7, false);
        Check(r.Take() == KeyCode.F10 && !r.Active, "first only");
        r.Begin(); r.Capture(KeyCode.Escape, false);
        Check(!r.Active && r.Take() == KeyCode.None, "cancel");
        r.Begin(); r.Capture(KeyCode.F7, false); r.Cancel();
        Check(!r.Active && r.Take() == KeyCode.None, "blur");
        string folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        try
        {
            Check(Tracks.Select(Tracks.Scan(folder), "") == -1, "empty");
            foreach (string name in new[] { "b.mp3", "a.WAV", "音乐 #1.ogg", "skip.txt" })
                File.WriteAllText(Path.Combine(folder, name), "sample");
            File.WriteAllBytes(Path.Combine(folder, "empty.wav"), new byte[0]);
            string[] songs = Tracks.Scan(folder);
            Check(songs.Length == 3 && songs[0] == "a.WAV", "filter");
            Check(Tracks.Select(songs, "B.MP3") == 1, "preferred");
            Check(Tracks.Select(songs, "..\\other.wav") == 0, "invalid preference");
            var uri = new Uri(Tracks.LocalUri(folder, songs[2]));
            Check(uri.IsFile && !uri.IsUnc && Path.GetFileName(uri.LocalPath) == songs[2], "local uri");
            Check(Rejects(folder, "..\\a.WAV"), "parent");
            Check(Rejects(folder, "https://example.invalid/song.mp3"), "remote");
            Check(Rejects(folder, "skip.txt"), "extension");
            Check(Rejects(folder, "empty.wav"), "empty file");
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        Console.WriteLine("PASS: " + count + " checks");
    }
}
