$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw 'Windows .NET Framework 4.x C# compiler was not found.'
}

$buildDir = Join-Path $root 'build'
$distDir = Join-Path $root 'dist'
New-Item -ItemType Directory -Path $buildDir -Force | Out-Null
New-Item -ItemType Directory -Path $distDir -Force | Out-Null

$icon = Join-Path $root 'assets\app.ico'
if (-not (Test-Path -LiteralPath $icon)) {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'tools\make-icon.ps1') | Out-Null
}

$audioDir = Join-Path $root 'assets\audio'
if (-not (Test-Path -LiteralPath (Join-Path $audioDir 'sfx_merge.wav'))) {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'tools\make-audio.ps1') | Out-Null
}
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'tools\make-music-cache.ps1') | Out-Null

$exeName = ([string][char]0x6D77) + ([string][char]0x514B) + ([string][char]0x65AF) + '2048.exe'
$out = Join-Path $distDir $exeName
$oldOut = Join-Path $distDir 'Augment2048.exe'
if (Test-Path -LiteralPath $oldOut) { Remove-Item -LiteralPath $oldOut -Force }
$sources = @(
    'src\AssemblyInfo.cs',
    'src\GameData.cs',
    'src\GameEngine.cs',
    'src\AudioManager.cs',
    'src\UserSettings.cs',
    'src\UiKit.cs',
    'src\GameForm.cs',
    'src\GameForm.Render.cs',
    'src\GameForm.Screens.cs'
) | ForEach-Object { Join-Path $root $_ }

$compilerArgs = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/debug-',
    "/out:$out",
    "/win32icon:$icon",
    ("/win32manifest:" + (Join-Path $root 'app.manifest')),
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll'
) + $sources

& $csc @compilerArgs
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

$distAudio = Join-Path $distDir 'assets\audio'
if (Test-Path -LiteralPath $distAudio) { Remove-Item -LiteralPath $distAudio -Recurse -Force }
New-Item -ItemType Directory -Path (Split-Path $distAudio -Parent) -Force | Out-Null
Copy-Item -LiteralPath $audioDir -Destination $distAudio -Recurse -Force

$item = Get-Item -LiteralPath $out
Write-Output ("BUILD_OK {0} ({1:N0} bytes)" -f $item.FullName, $item.Length)
