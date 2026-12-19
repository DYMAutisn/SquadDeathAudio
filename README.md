# SDR · Ravenfield 小队阵亡音频

[English](README.md) · [使用指南](docs/PlayerGuide.md) · [编译与测试](docs/BUILD.md)

小队成员阵亡时，SDR 自动播放你选中的音效或音乐。插件监听游戏原生死亡事件，不逐帧遍历士兵。玩家自己阵亡、其他小队阵亡和静默移除不会触发播放。

## 安装

1. 确保 Ravenfield 已安装 **BepInEx 5（Mono）**，退出游戏。
2. 在 **Releases** 下载 **SDR-1.3.0.zip**，不要下载 GitHub 自动生成的 Source code 源码包。
3. 解压到 `ravenfield.exe` 所在目录，合并 `BepInEx` 文件夹。升级时保留已有音频和配置。
4. 启动游戏，在主菜单或暂停后按 **F6** 打开面板。点击标题下的「界面语言 / Language」切换中文和英文。

点击「试听」即可测试内置提示音。自定义音频请放入 `BepInEx/plugins/SquadDeathAudio/Audio/`，再点击「重新扫描」并选曲。支持 OGG Vorbis、WAV 和 MP3，长音乐推荐 OGG。MP3 支持取决于 Unity 解码器。

| 模式 | 播放中又有队员阵亡时 |
| --- | --- |
| 单次（默认） | 忽略新请求，不排队，当前音频播完后才接受下一次触发。 |
| 叠播 | 独立播放新声音，不打断现有声音。默认最多 8 路。 |

窗口可以移动、缩放、改键和调节音量。安装 RF In-Game Translator 后可自动跟随其字体和字号，不安装也能独立使用。如果 F6 同时打开两个窗口，请修改其中一个快捷键。

## 源码与反馈

`src/` 是插件源码，`tests/` 是独立检查和模拟字体测试。[编译与测试](docs/BUILD.md) 说明了如何使用本地游戏程序集重建 DLL。仓库不包含游戏库、个人音乐或字体文件。本项目有 AI 辅助开发，未提供实测 FPS 数据。

# SDR for Ravenfield

[中文说明](README.zh-CN.md) · [Player guide / 使用指南](docs/PlayerGuide.md) · [Build and test](docs/BUILD.md)

SDR plays a sound or music track when a member of your squad dies. It listens to Ravenfield’s built-in death event rather than scanning every soldier each frame. It ignores your own death, other squads and silent removals.

## Install

1. Install **BepInEx 5 (Mono)** for Ravenfield. Exit the game.
2. Download **SDR-1.3.0.zip** from **Releases**, not GitHub’s automatic *Source code* archive.
3. Extract the archive into the directory containing `ravenfield.exe`. Merge the `BepInEx` folders. Keep your existing audio and settings when updating.
4. Start Ravenfield and press **F6** in the main menu or while paused. Click **界面语言 / Language** below the title to switch to English.

Try **Preview** to hear the built-in chime. To use your own audio, put an OGG Vorbis, WAV or MP3 file in `BepInEx/plugins/SquadDeathAudio/Audio/`, click **Rescan** and select the track. Long tracks work best with OGG. MP3 support depends on Unity’s decoder.

| Mode | What happens when another squadmate dies? |
| --- | --- |
| Single (default) | While a track is playing, new requests are ignored, not queued. |
| Overlap | Another copy starts without interrupting the previous one. Default limit: 8 simultaneous sounds. |

SDR supports English and Simplified Chinese. You can move and resize the panel, change the hotkey and adjust the volume. If **RF In-Game Translator** is installed, SDR can follow its font and size. RFGT is optional. If both windows open on F6, rebind one of them.

## Source and verification

`src/` contains the plugin; `tests/` contains standalone checks and a simulated font provider. [Build instructions](docs/BUILD.md) explain how to reproduce the DLL using local game assemblies. No game libraries, music or fonts are included. The project was developed with AI assistance. No FPS benchmark is claimed.
