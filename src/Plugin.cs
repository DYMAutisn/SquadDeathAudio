using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.Networking;

[assembly: System.Reflection.AssemblyVersion("1.3.0.0")]
namespace SquadDeathAudio
{
    [BepInPlugin("rf.squaddeathaudio", "SDR", "1.3.0")]
    public sealed partial class Plugin : BaseUnityPlugin
    {
        private ConfigEntry<bool> enabledMod, overlap;
        private ConfigEntry<int> volume, maxVoices;
        private ConfigEntry<string> file;
        private ConfigEntry<KeyCode> menuKey;
        private ActorManager manager;
        private string folder;
        private string[] files = new string[0];
        private int selected = -1;
        private int pending;
        private AudioClip clip;
        private UnityWebRequest request;
        private string status, trackLabel;
        private ConfigEntry<string> language;
        private PanelText ui;
        private AudioStatus audioStatus;
        private int duration;

        private void RefreshLanguage()
        {
            ui = new PanelText(language.Value, maxVoices.Value);
            status = ui.Describe(audioStatus, duration);
            RefreshKeyLabel();
        }

        private void SetStatus(AudioStatus state, int seconds = 0)
        {
            audioStatus = state;
            duration = seconds;
            status = ui.Describe(state, seconds);
        }
        private readonly List<Voice> voices = new List<Voice>();

        private sealed class Voice
        {
            public AudioSource Source;
            public int StartFrame = -1;
            public bool Busy { get { return StartFrame == Time.frameCount || Source.isPlaying; } }
        }

        private void Awake()
        {
            enabledMod = Config.Bind("Playback", "Enabled", true, "启用小队阵亡音频。");
            overlap = Config.Bind("Playback", "AllowOverlap", false, "开启：每次阵亡叠加播放；关闭：播放中忽略新阵亡，不补播。");
            volume = Config.Bind("Playback", "Volume", 65, new ConfigDescription("音量百分比。", new AcceptableValueRange<int>(0, 100)));
            maxVoices = Config.Bind("Playback", "MaxVoices", 8, new ConfigDescription("叠播上限。超过时忽略新触发，不中断已有声音。", new AcceptableValueRange<int>(1, 32)));
            file = Config.Bind("Playback", "File", "", "Audio 目录内的文件名，留空自动选择首个文件。");
            menuKey = Config.Bind("Interface", "MenuKey", DefaultKey, "打开或关闭设置面板。");
            if (!KeyRecorder.Allowed(menuKey.Value)) menuKey.Value = DefaultKey;
            folder = Path.Combine(Path.GetDirectoryName(Info.Location), "Audio");
            liveVolume = volume.Value;
            percent = liveVolume + "%";
            savedBounds = Config.Bind("Interface", "WindowBounds", "", "SDR 窗口位置和大小：X,Y,宽,高。清空后恢复居中。");
            language = Config.Bind("Interface", "Language", "中文", "界面语言 / Language: 中文 or EN");
            RefreshLanguage();
            panel = gameObject.AddComponent<SdrPanel>();
            panel.enabled = false;
            panel.Owner = this;
            Logger.LogInfo("SDR ready. Audio directory: " + folder);
        }

        private void Start() { Rescan(); }

        private void Update()
        {
            ActorManager current = ActorManager.instance;
            if (!current) current = null; // Unity can retain a managed wrapper after scene unload.
            if (!ReferenceEquals(current, manager))
            {
                Detach();
                manager = current;
                if (manager != null) manager.onActorDied += OnDeath;
            }
            UpdateShortcut();
            if (request == null || !request.isDone) return;
            FinishLoad();
            if (clip != null && pending > 0)
            {
                int count = pending;
                pending = 0;
                for (int i = 0; i < count; ++i) Play();
            }
        }

        private void Detach()
        {
            if (!ReferenceEquals(manager, null)) manager.onActorDied -= OnDeath;
            manager = null;
            StopPlayback();
        }

        private void OnDeath(Actor actor, Squad formerSquad, bool silent)
        {
            // Use the snapshot from Actor.Die: the victim may already have left the squad.
            try
            {
                if (!enabledMod.Value || actor == null || formerSquad == null) return;
                FpsActorController player = FpsActorController.instance;
                if (player == null || player.actor == null) return;
                if (Trigger.Matches(player.playerSquad, formerSquad,
                    actor == player.actor, silent) && formerSquad.members.Contains(player))
                    Play();
            }
            catch (Exception e) { Logger.LogError(e); } // Never interrupt the game's other listeners.
        }

        private void Play()
        {
            if (!enabledMod.Value) return;
            Voice voice = null;
            int playing = 0;
            foreach (Voice candidate in voices)
            {
                if (candidate.Busy) ++playing;
                else if (voice == null) voice = candidate;
            }
            if (!Trigger.Accept(overlap.Value, playing, pending, maxVoices.Value)) return;
            if (request != null) { ++pending; return; }
            if (clip == null) return;
            if (voice == null)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0;
                source.priority = 32;
                source.ignoreListenerPause = true;
                voice = new Voice { Source = source };
                voices.Add(voice);
            }
            voice.Source.volume = liveVolume / 100f;
            voice.Source.clip = clip;
            voice.Source.Play();
            voice.StartFrame = Time.frameCount;
        }

        private void StopPlayback()
        {
            pending = 0;
            foreach (Voice v in voices)
            {
                v.Source.Stop();
                v.Source.clip = null;
                v.StartFrame = -1;
            }
        }

        private void Rescan()
        {
            try { files = Tracks.Scan(folder); }
            catch (Exception e) { Logger.LogWarning(e); files = new string[0]; }
            SelectTrack(Tracks.Select(files, file.Value));
        }

        private void ReleaseTrack()
        {
            StopPlayback();
            if (request != null) { request.Abort(); request.Dispose(); request = null; }
            if (clip != null) { Destroy(clip); clip = null; }
        }

        private void SelectTrack(int index)
        {
            ReleaseTrack();
            selected = index;
            trackLabel = index < 0 ? null : (index + 1) + " / " + files.Length + "     " + files[index];
            if (index < 0) { UseChime(AudioStatus.Missing); return; }
            string name = files[index];
            file.Value = name;
            string ext = Path.GetExtension(name).ToLowerInvariant();
            AudioType type = ext == ".ogg" ? AudioType.OGGVORBIS : ext == ".mp3" ? AudioType.MPEG : AudioType.WAV;
            try
            {
                string uri = Tracks.LocalUri(folder, name);
                request = UnityWebRequestMultimedia.GetAudioClip(uri, type);
                ((DownloadHandlerAudioClip)request.downloadHandler).compressed = type != AudioType.WAV;
                request.SendWebRequest();
                SetStatus(AudioStatus.Loading);
            }
            catch (Exception e)
            {
                ReleaseTrack();
                Logger.LogWarning(e);
                UseChime(AudioStatus.LoadFailed);
            }
        }

        private void FinishLoad()
        {
            using (UnityWebRequest done = request)
            {
                request = null;
                try
                {
                    if (done.result != UnityWebRequest.Result.Success) throw new IOException(done.error);
                    clip = DownloadHandlerAudioClip.GetContent(done);
                    if (clip == null || clip.loadState == AudioDataLoadState.Failed || clip.length <= 0)
                        throw new InvalidDataException("Cannot decode audio.");
                    SetStatus(AudioStatus.Ready, (int)clip.length);
                    Logger.LogInfo("Loaded " + files[selected] + " (" + clip.length + " s)");
                }
                catch (Exception e)
                {
                    if (clip != null) Destroy(clip);
                    Logger.LogWarning(files[selected] + ": " + e.Message);
                    UseChime(AudioStatus.DecodeFailed);
                }
            }
        }

        private void UseChime(AudioStatus reason)
        {
            const int rate = 22050;
            float[] samples = new float[rate * 2];
            double[] notes = { 440, 329.6276, 220 };
            for (int i = 0; i < samples.Length; ++i)
            {
                for (int n = 0; n < notes.Length; ++n)
                {
                    double t = (double)i / rate - n * 0.24;
                    if (t < 0) break;
                    double phase = 2 * Math.PI * notes[n] * t;
                    double env = Math.Min(1, t * 75) * Math.Exp(-3.7 * t) * Math.Min(1, (samples.Length - i) / 1500.0);
                    samples[i] += (float)(0.31 * env * (Math.Sin(phase) + 0.22 * Math.Sin(2.01 * phase)));
                }
            }
            clip = AudioClip.Create("Last Call", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            SetStatus(reason);
        }

        private void OnDisable() { CloseMenu(); Detach(); }
        private void OnDestroy()
        {
            Detach();
            ReleaseTrack();
            foreach (Voice v in voices) Destroy(v.Source);
            if (panel != null) Destroy(panel);
            if (ownedFallback != null) Destroy(ownedFallback);

        }
    }
}
