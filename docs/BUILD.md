# Build and test / 编译与测试

## Requirements / 环境

- Windows x64, PowerShell 5.1+, .NET SDK **8.0.428** (Roslyn) and .NET Framework 4.x for the test runner.
- A local Ravenfield installation with BepInEx 5 for Mono. Reference environment: Unity 2020.3.49 and BepInEx 5.4.23.5. No RFGT installation is needed to compile.
- The scripts reference `ravenfield_Data/Managed/` and `BepInEx/core/BepInEx.dll` under the game directory. Do not commit those assemblies.

在仓库根目录打开 PowerShell。将下例中的路径改为包含 `ravenfield.exe` 的实际游戏目录。测试需要 Windows 自带的 .NET Framework 编译器，构建使用 .NET SDK 8.0.428。无需下载或提交游戏 DLL。

## Commands / 命令

Replace the example path with your game directory. Run from the repository root:

```powershell
$game = 'D:\SteamLibrary\steamapps\common\Ravenfield'
.\test.ps1 -Game $game
.\build.ps1 -Game $game
```

If `dotnet.exe` is not on PATH, specify it explicitly / 若 SDK 不在 PATH 中：

```powershell
.\build.ps1 -Game $game -Dotnet 'C:\Program Files\dotnet\dotnet.exe'
```

Building writes `dist/`, `SDR-1.3.0.zip` and `SHA256SUMS.txt` to the repository root. It does not install anything unless `-Install` is passed. Exit the game before installing. The build uses the local SDK and game libraries, with no package restore.

默认只构建，不安装。退出游戏后可在构建命令后加 `-Install`，将 DLL 和使用说明复制到游戏目录。不会删除自定义音频。

## Verification / 核验

```powershell
Get-FileHash .\dist\BepInEx\plugins\SquadDeathAudio\SquadDeathAudio.dll -Algorithm SHA256
Get-FileHash .\SDR-1.3.0.zip -Algorithm SHA256
```

Use the DLL hash for a rebuild with matching references and compiler. The ZIP hash checks the original download only: timestamps or documentation can change it. A matching checksum is not a security review. BepInEx plugins run with the game process’s permissions.

复现编译请比对 DLL 哈希。ZIP 包含时间戳，重新打包后哈希可能不同。校验和用于核对文件，不是安全保证。BepInEx 插件以游戏进程的权限运行。

## Test scope / 测试范围

`tests/Checks.cs` covers trigger rules, local file selection, key recording, language and window bounds. `tests/FontChecks.cs` simulates an optional RFGT provider. These tests do not run Unity. For an in-game check, try both playback modes, switch language and font, reload a map and verify that only your squad triggers playback.

独立测试和模拟字体测试不能代替实机测试。建议进游戏验证队员连续阵亡、切换地图、音频解码、界面和字体联动。请勿把测试通过当作 FPS 实测数据。
