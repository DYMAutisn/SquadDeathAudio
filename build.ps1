param(
    [Parameter(Mandatory=$true)][string]$Game,
    [string]$Dotnet = '',
    [switch]$Install
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
if (!$Dotnet) { $Dotnet = (Get-Command dotnet.exe).Source }
$csc = Join-Path (Split-Path $Dotnet) 'sdk\8.0.428\Roslyn\bincore\csc.dll'
if (!(Test-Path $csc)) { throw 'Requires .NET SDK 8.0.428. Set -Dotnet to the full path of dotnet.exe.' }
$managed = Join-Path $Game 'ravenfield_Data\Managed'
$core = Join-Path $Game 'BepInEx\core\BepInEx.dll'
$out = Join-Path $PSScriptRoot 'dist\BepInEx\plugins\SquadDeathAudio'
New-Item -ItemType Directory -Force "$out\Audio" | Out-Null
$refs = @("/reference:$core")
foreach ($lib in 'mscorlib','System','System.Core','netstandard','Assembly-CSharp','UnityEngine','UnityEngine.CoreModule','UnityEngine.AudioModule','UnityEngine.UI','Unity.TextMeshPro','UnityEngine.IMGUIModule','UnityEngine.InputLegacyModule','UnityEngine.TextRenderingModule','UnityEngine.UnityWebRequestModule','UnityEngine.UnityWebRequestAudioModule') {
    $refs += "/reference:$managed\$lib.dll"
}
$sources = 'KeyRecorder','Panel','PanelBounds','PanelText','Plugin','Rules','Shortcuts','TranslatorFont' | ForEach-Object { Join-Path $PSScriptRoot "src\$_.cs" }
$dll = Join-Path $out 'SquadDeathAudio.dll'
& $Dotnet $csc /nologo /noconfig /nostdlib+ /deterministic+ /target:library /optimize+ /debug- "/out:$dll" $refs $sources
if ($LASTEXITCODE) { throw 'Build failed' }
Copy-Item "$PSScriptRoot\docs\PlayerGuide.md" "$out\README.md"
Copy-Item "$PSScriptRoot\Audio.txt" "$out\Audio\Audio.txt"
$zip = Join-Path $PSScriptRoot 'SDR-1.3.0.zip'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.IO.Compression
$stream = [IO.File]::Create($zip)
try {
    $archive = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create)
    foreach ($name in 'SquadDeathAudio.dll','README.md','Audio/Audio.txt') {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, "$out\$name", "BepInEx/plugins/SquadDeathAudio/$name") | Out-Null
    }
} finally { if ($archive) { $archive.Dispose() }; $stream.Dispose() }

$hashes = foreach ($item in $dll,$zip) { (Get-FileHash $item -Algorithm SHA256).Hash + '  ' + (Split-Path $item -Leaf) }
$hashes | Set-Content -Encoding ascii "$PSScriptRoot\SHA256SUMS.txt"
$hashes
if ($Install) {
    if (Get-Process ravenfield -ErrorAction SilentlyContinue) { throw 'Please exit Ravenfield first.' }
    $target = Join-Path $Game 'BepInEx\plugins\SquadDeathAudio'
    New-Item -ItemType Directory -Force "$target\Audio" | Out-Null
    Copy-Item $dll,"$out\README.md" $target
    Copy-Item "$out\Audio\Audio.txt" "$target\Audio"
    Write-Host "Installed to $target"
}
