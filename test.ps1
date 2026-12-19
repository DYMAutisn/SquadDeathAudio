param([Parameter(Mandatory=$true)][string]$Game)
$ErrorActionPreference = 'Stop'
$temp = Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString())
New-Item -Type Directory $temp | Out-Null
try {
    $core = Join-Path $Game 'ravenfield_Data\Managed\UnityEngine.CoreModule.dll'
    Copy-Item $core $temp
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 "/r:$core" "/out:$temp\Checks.exe" "$PSScriptRoot\src\Rules.cs" "$PSScriptRoot\src\PanelBounds.cs" "$PSScriptRoot\src\PanelText.cs" "$PSScriptRoot\src\KeyRecorder.cs" "$PSScriptRoot\tests\Checks.cs"
    if ($LASTEXITCODE) { throw 'Test compilation failed.' }
    & "$temp\Checks.exe"
    if ($LASTEXITCODE) { throw 'Tests failed.' }
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 "/out:$temp\FontChecks.exe" "$PSScriptRoot\src\TranslatorFont.cs" "$PSScriptRoot\src\PanelBounds.cs" "$PSScriptRoot\tests\FontChecks.cs"
    if ($LASTEXITCODE) { throw 'Font test compilation failed.' }
    & "$temp\FontChecks.exe"
    if ($LASTEXITCODE) { throw 'Font tests failed.' }
} finally { Remove-Item -LiteralPath $temp -Force -Recurse }
