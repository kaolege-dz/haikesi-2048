Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$audioDir = Join-Path $root 'assets\audio'
if (-not (Test-Path -LiteralPath $audioDir)) {
    New-Item -ItemType Directory -Path $audioDir | Out-Null
}

$sampleRate = 22050

function Write-Sfx([string]$Name, [string]$Recipe, [double]$Gain) {
    $notes = @()
    foreach ($part in $Recipe.Split(',')) {
        $bits = $part.Split(':')
        $notes += [PSCustomObject]@{ Freq = [double]$bits[0]; Duration = [double]$bits[1]; Wave = [string]$bits[2] }
    }
    $totalSamples = 0
    foreach ($n in $notes) { $totalSamples += [int]($n.Duration * $sampleRate) }
    $pcm = New-Object byte[] ($totalSamples * 2)
    $cursor = 0
    $wrapped = 0.0
    $rng = New-Object System.Random(2048)
    foreach ($n in $notes) {
        $count = [int]($n.Duration * $sampleRate)
        for ($i = 0; $i -lt $count; $i++) {
            $t = $i / [double]$sampleRate
            $phase = ($n.Freq * $t) - [Math]::Floor($n.Freq * $t)
            $value = 0.0
            if ($n.Wave -eq 'square') {
                $value = if ($phase -lt 0.5) { 1.0 } else { -1.0 }
            } elseif ($n.Wave -eq 'triangle') {
                $value = 1.0 - 4.0 * [Math]::Abs($phase - 0.5)
            } else {
                $value = [Math]::Sin(2.0 * [Math]::PI * $phase)
            }
            $attack = [Math]::Min(1.0, $i / (0.004 * $sampleRate))
            $release = [Math]::Min(1.0, ($count - 1 - $i) / (0.012 * $sampleRate))
            $wrapped += ($value * $attack * $release - $wrapped) * 0.22
            $sample = [int]([Math]::Max(-1.0, [Math]::Min(1.0, $wrapped * $Gain)) * 32767.0)
            $bytes = [BitConverter]::GetBytes([Int16]$sample)
            $pcm[$cursor * 2] = $bytes[0]
            $pcm[$cursor * 2 + 1] = $bytes[1]
            $cursor++
        }
    }

    $path = Join-Path $audioDir ("sfx_{0}.wav" -f $Name)
    $stream = [System.IO.File]::Create($path)
    $writer = New-Object System.IO.BinaryWriter($stream)
    $dataLength = $pcm.Length
    $writer.Write([System.Text.Encoding]::ASCII.GetBytes('RIFF'))
    $writer.Write([UInt32](36 + $dataLength))
    $writer.Write([System.Text.Encoding]::ASCII.GetBytes('WAVE'))
    $writer.Write([System.Text.Encoding]::ASCII.GetBytes('fmt '))
    $writer.Write([UInt32]16)
    $writer.Write([UInt16]1)
    $writer.Write([UInt16]1)
    $writer.Write([UInt32]$sampleRate)
    $writer.Write([UInt32]($sampleRate * 2))
    $writer.Write([UInt16]2)
    $writer.Write([UInt16]16)
    $writer.Write([System.Text.Encoding]::ASCII.GetBytes('data'))
    $writer.Write([UInt32]$dataLength)
    $writer.Write($pcm)
    $writer.Flush()
    $writer.Dispose()
    $stream.Dispose()
}

Write-Sfx 'click'   '880:0.024:square,1100:0.022:triangle' 0.22
Write-Sfx 'move'    '260:0.034:square,220:0.028:triangle' 0.24
Write-Sfx 'merge'   '392:0.045:square,523:0.075:triangle' 0.36
Write-Sfx 'target'  '659:0.050:square,784:0.050:square,1047:0.095:triangle' 0.37
Write-Sfx 'item'    '440:0.035:square,660:0.040:square,880:0.065:triangle' 0.34
Write-Sfx 'buy'     '988:0.045:square,1319:0.085:triangle' 0.37
Write-Sfx 'select'  '523:0.040:square,659:0.045:square,784:0.075:triangle' 0.33
Write-Sfx 'error'   '196:0.070:square,147:0.110:square' 0.33
Write-Sfx 'tick'    '1200:0.026:square' 0.20
Write-Sfx 'submit'  '523:0.050:square,659:0.050:square,784:0.050:square,1047:0.130:triangle' 0.39
Write-Sfx 'victory' '523:0.080:square,659:0.080:square,784:0.080:square,1047:0.120:triangle,784:0.070:square,1047:0.230:triangle' 0.40
Write-Sfx 'defeat'  '392:0.100:triangle,330:0.100:triangle,262:0.130:square,196:0.260:triangle' 0.34

Write-Output ("AUDIO_OK {0} sound effects" -f (Get-ChildItem -LiteralPath $audioDir -Filter 'sfx_*.wav').Count)
