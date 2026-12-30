param([string]$FfmpegPath = $env:FFMPEG_PATH)

$root = Split-Path -Parent $PSScriptRoot
$audioDir = Join-Path $root 'assets\audio'
$cacheDir = Join-Path $audioDir 'cache'
$tracks = @(Get-ChildItem -LiteralPath $audioDir -Filter '*.mp3' -File)
if ($tracks.Count -eq 0) {
    Write-Output 'MUSIC_CACHE_SKIPPED 0 tracks'
    exit 0
}

$stale = @()
foreach ($track in $tracks) {
    $cache = Join-Path $cacheDir ($track.BaseName + '.wav')
    if (-not (Test-Path -LiteralPath $cache) -or ((Get-Item -LiteralPath $cache).LastWriteTimeUtc -lt $track.LastWriteTimeUtc)) {
        $stale += $track
    }
}
if ($stale.Count -eq 0) {
    Write-Output ("MUSIC_CACHE_OK {0} tracks" -f $tracks.Count)
    exit 0
}

if (-not $FfmpegPath) {
    $cmd = Get-Command ffmpeg -ErrorAction SilentlyContinue
    if ($cmd) { $FfmpegPath = $cmd.Source }
}
if (-not $FfmpegPath -or -not (Test-Path -LiteralPath $FfmpegPath)) {
    throw 'ffmpeg.exe was not found. Put it on PATH or set FFMPEG_PATH.'
}

New-Item -ItemType Directory -Path $cacheDir -Force | Out-Null
foreach ($track in $tracks) {
    $cache = Join-Path $cacheDir ($track.BaseName + '.wav')
    if (-not ($stale -contains $track)) { continue }
    & $FfmpegPath -y -hide_banner -loglevel error -i $track.FullName -vn -map 0:a:0 -ac 1 -ar 32000 -c:a pcm_s16le $cache
    if ($LASTEXITCODE -ne 0) { throw "Cache conversion failed: $($track.Name)" }
    Write-Output ("CACHE {0} -> {1}" -f $track.Name, (Split-Path $cache -Leaf))
}
Write-Output ("MUSIC_CACHE_OK {0} tracks" -f (Get-ChildItem -LiteralPath $cacheDir -Filter '*.wav' -File).Count)
