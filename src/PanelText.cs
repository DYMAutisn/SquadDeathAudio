using System;

namespace SquadDeathAudio
{
    // Only labels change when switching languages. Keep filenames and audio state untouched.
    internal sealed class PanelText
    {
        public readonly bool English;
        public readonly string Language, Close, On, Off, Single, SingleSelected, Mix, MixSelected;
        public readonly string SingleHint, MixHint, Volume, BuiltIn, Rescan, Previous, Next, Preview, Stop, Folder;
        public readonly string Loading, Missing, LoadFailed, DecodeFailed, Ready, Hotkey, Cancel, SetKey, Reset;
        public readonly string Listen, Invalid, SaveFailed;

        public PanelText(string language, int limit)
        {
            English = string.Equals(language, "EN", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(language, "English", StringComparison.OrdinalIgnoreCase);
            Language = English ? "界面语言 / Language: EN" : "界面语言 / Language: 中文";
            Close = English ? "Close" : "关闭";
            On = English ? "● Enabled" : "● 启用";
            Off = English ? "○ Disabled" : "○ 停用";
            Single = English ? "○ Single" : "○ 单次";
            SingleSelected = English ? "● Single" : "● 单次";
            Mix = English ? "○ Overlap" : "○ 叠播";
            MixSelected = English ? "● Overlap" : "● 叠播";
            SingleHint = English ? "For long tracks. Ignores new requests during playback." : "适合长音频，播放期间忽略新请求。";
            MixHint = English ? "Up to " + limit + " sounds at once. Existing sounds keep playing." : "独立叠播放，最多" + limit + "路，不打断现有。";
            Volume = English ? "Volume" : "播放音量";
            BuiltIn = English ? "Built-in    /    Last Call    0:02" : "内置提示音    /    Last Call    0:02";
            Rescan = English ? "Rescan" : "重新扫描";
            Previous = English ? "Previous" : "上一首";
            Next = English ? "Next" : "下一首";
            Preview = English ? "Preview" : "试听";
            Stop = English ? "Stop all" : "全部停止";
            Folder = (English ? "Folder" : "音频目录") + "   BepInEx / plugins / SquadDeathAudio / Audio";
            Loading = English ? "Loading…" : "正在加载…";
            Missing = English ? "No audio found. Using the built-in chime." : "未找到音频，使用内置提示音";
            LoadFailed = English ? "Load failed. Using the built-in chime." : "加载失败，使用内置提示音";
            DecodeFailed = English ? "Decoding failed. Using the built-in chime." : "解码失败，使用内置提示音";
            Ready = English ? "Ready" : "已就绪";
            Hotkey = English ? "Hotkey: " : "窗口快捷键：";
            Cancel = English ? "Cancel" : "取消录制";
            SetKey = English ? "Set hotkey" : "设置快捷键";
            Reset = English ? "Reset to default" : "恢复默认";
            Listen = English ? "Press a key (Esc: cancel)" : "请按单键，Esc 取消";
            Invalid = English ? "Single key only (Esc: exit)" : "仅支持单键，Esc 取消";
            SaveFailed = English ? "Save failed" : "保存失败";
        }

        public string Describe(AudioStatus state, int seconds)
        {
            switch (state)
            {
                case AudioStatus.Missing: return Missing;
                case AudioStatus.LoadFailed: return LoadFailed;
                case AudioStatus.DecodeFailed: return DecodeFailed;
                case AudioStatus.Ready: return string.Format("{0}   {1}:{2:00}", Ready, seconds / 60, seconds % 60);
                default: return Loading;
            }
        }
    }

    internal enum AudioStatus { Loading, Missing, LoadFailed, DecodeFailed, Ready }
    internal enum KeyNotice { None, Listen, Invalid, SaveFailed }
}
