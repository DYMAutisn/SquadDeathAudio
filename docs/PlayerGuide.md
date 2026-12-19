# SDR 1.3.0 · Player guide / 使用指南

## English

Install BepInEx 5 (Mono) for Ravenfield first. Exit the game, then merge the BepInEx folder from SDR-1.3.0.zip into the folder containing ravenfield.exe. Do not replace the entire BepInEx directory.

Press **F6** in the main menu or while paused. Switch to English with **界面语言 / Language**. Drag the title bar to move the window or its edges to resize. Select **Set hotkey** to bind a single key. Esc cancels recording. If F6 also opens RF In-Game Translator, change one hotkey. RFGT is optional. SDR can follow the window font and size of RFGT 3.0.0 without changing its settings.

Put trusted audio files directly in `BepInEx/plugins/SquadDeathAudio/Audio/` (no subfolders). Use OGG Vorbis, WAV (16-bit PCM recommended) or MP3 if supported by Unity. Maximum file size: 96 MiB. Click **Rescan**, select a track and choose **Preview**. If no file can be loaded, SDR uses a two-second chime.

**Single** ignores new requests during playback, with no queue. **Overlap** plays independent copies up to the configured limit (default 8). Start with low volume. Changing tracks, rescanning, disabling SDR or clicking **Stop all** stops playback. SDR reacts to other members of your own squad, not all friendly soldiers.

Settings are stored in `BepInEx/config/rf.squaddeathaudio.cfg`. Exit the game before editing it. To uninstall, remove only `BepInEx/plugins/SquadDeathAudio/SquadDeathAudio.dll`. Keep the Audio folder and configuration if desired.

## 中文
需要 BepInEx 5（Mono）。将压缩包里的 BepInEx 目录合并到 ravenfield.exe 所在目录，升级时覆盖同名 DLL，保留自己的音频文件及配置。为兼容 1.0.0，DLL、插件目录和配置文件名不变。

- 在主菜单或按 Esc 暂停后按 F6 开关面板。拖动标题栏移动窗口，拖动四边或四角调整大小，松手保存。清空配置中的 WindowBounds 可恢复默认位置与大小。
- 只响应本地玩家仍在该小队时其他成员的非静默阵亡，忽略自己、其他小队、离队和静默移除。
- 「单次」（默认）：播放期间的新阵亡直接忽略，播完才接受下一次，适合长音乐。没有固定冷却时间。
- 「叠播」：每次阵亡从头开始一份独立声音，不打断前面的音频。默认最多同时 8 路，满时忽略新触发。建议先调低音量。
- 试听遵循同样的规则。切换叠播模式不会打断正在播放的声音。禁用、换曲、重新扫描、切换对局管理器或点击全部停止会停止声音。

## 跟随字体 / Font sync

安装并启用 RF In-Game Translator (RFGT) 时，SDR 自动跟随其窗口字体与字号，无需另设。面板关闭时不检查字体；再次打开时读取当前字体。若文字超出按钮或标签的可用空间，则单独缩小。字体同步不改变 SDR 的语种、颜色或音频。

兼容目标为 RFGT 3.0.0。SDR 通过 BepInEx 找到 RFGT，调用该版本的内部缓存方法 GetChineseFont，并读取 Window Appearance / FontSize。SDR 不修改 RFGT 的文件与设置，不销毁借用的字体。RFGT 缺失、停用、字体不可用或内部接口不兼容时使用 SDR 自带的系统字体选择逻辑。若换版后字体不同步，请提供两个插件的版本号。


## 界面语言 / Language

点击标题下方的「界面语言 / Language」整行按钮，在中文和 EN 之间即时切换。默认中文，自动保存到 SDR 配置的 [Interface] Language 项。切换不重载音频，也不修改 RFGT 的语言。


## 自定义音频

把文件直接放在 BepInEx\plugins\SquadDeathAudio\Audio 目录。支持 OGG Vorbis、WAV（推荐 PCM 16 位）、MP3（受 Unity 解码器限制）。长音乐推荐 OGG。无需改名。点击重新扫描，用上一首或下一首选择并试听。只加载一首，叠播共用音频数据。

首次按文件名排序选取，以后记住选择。没有文件或解码失败时使用内置 2 秒提示音。加载期间的有效阵亡会等加载完成后再播放，仍受叠播规则限制。异常见 BepInEx\LogOutput.log。

## 设置

首次启动生成 BepInEx\config\rf.squaddeathaudio.cfg。面板修改自动保存。退出游戏后也可编辑配置：Enabled 启用、AllowOverlap 叠播、MaxVoices 并发数（1–32）、Volume 百分比、File 文件名、MenuKey 面板按键（默认 F6）。若 RF In-Game Translator 也绑定了 F6，可退出游戏后将其配置 dym.autisn.rf-ingame-translator.cfg 的 WindowKey 改为其他空闲键。

卸载时退出游戏，删除 BepInEx\plugins\SquadDeathAudio\SquadDeathAudio.dll，可保留音乐和设置。

## 快捷键与使用边界

点击「设置快捷键」再按单个字母、数字、F1–F15 或常用标点键。Esc 取消，失焦时也会取消录制。「恢复默认」将窗口按键恢复为 F6。若与翻译插件同键，两者仍可能同时响应。如果窗口重叠，可先关闭翻译窗口或退出游戏编辑 MenuKey。组合键不作为快捷键。

每个文件最多 96 MiB，不读取子目录、空文件、链接文件或网络地址。文件大小不等于解码后的内存占用，长音乐推荐 OGG。请只用来源可信的音频。面板隐藏时禁用绘制组件；使用游戏 ActorManager.onActorDied 提供的死亡前小队，不轮询士兵列表。每帧检查管理器变化和快捷键；正在加载时还检查异步请求。音源按需建立、复用，音量拖动结束才写配置。
