#requires -Version 5.1
<#
.SYNOPSIS
    Erzeugt die lokalen Testquellen für VerifyAuto, Verify und CheckUI.
.DESCRIPTION
    Aufruf im Projektordner: .\tests\make-fixtures.ps1
    Erfordert einen FFmpeg-Vollbuild mit x264, x265, VP9, Opus, MP3 und DTS.
    Erneute Aufrufe ersetzen nur die unten benannten Testquellen in work.
    Die HDR-Muster dienen zur Formatprüfung, nicht zur Farbkalibrierung.
#>
[CmdletBinding()]
param(
    [string] $FFmpeg = 'ffmpeg.exe'
)

$ErrorActionPreference = 'Stop'
$encoder = (Get-Command -Name $FFmpeg -CommandType Application -ErrorAction Stop |
    Select-Object -First 1).Source
$work = Join-Path (Split-Path -Parent $PSScriptRoot) 'work'
foreach ($directory in 'fixtures', 'smartfixtures', 'edge', 'edge/more') {
    [void] [System.IO.Directory]::CreateDirectory((Join-Path $work $directory))
}

function New-VideoFixture {
    param([string] $Name, [string[]] $Options)
    Write-Host "Erzeuge $Name"
    $target = Join-Path $work $Name
    & $encoder -nostdin -hide_banner -loglevel error -y @Options $target
    if ($LASTEXITCODE -ne 0) {
        throw "FFmpeg konnte $Name nicht erstellen (Exitcode $LASTEXITCODE)."
    }
}

# Unterschiedliche Frequenzen für die sechs Kanäle der Mehrkanaltests.
$tone = 'sine=frequency=450:sample_rate=48000:duration=1'
$surround = 'aevalsrc=0.11*sin(440*2*PI*t)|0.10*sin(460*2*PI*t)|0.10*sin(480*2*PI*t)|0.07*sin(80*2*PI*t)|0.07*sin(530*2*PI*t)|0.07*sin(580*2*PI*t):s=48000:d=1:c=5.1'
$video = @('-f', 'lavfi', '-i', 'testsrc2=size=320x180:rate=24:duration=1')
$mono = @('-f', 'lavfi', '-i', $tone)
$six = @('-f', 'lavfi', '-i', $surround)
$avc = @('-c:v', 'libx264', '-preset', 'veryfast', '-pix_fmt', 'yuv420p')
$hevc = @('-c:v', 'libx265', '-preset', 'ultrafast')
$aac = @('-c:a', 'aac', '-ac', '2', '-b:a', '192k')
$pq = @(
    '-vf', 'format=yuv420p10le,setparams=range=limited:color_primaries=bt2020:color_trc=smpte2084:colorspace=bt2020nc',
    '-pix_fmt', 'yuv420p10le', '-color_primaries:v', 'bt2020', '-colorspace:v', 'bt2020nc',
    '-color_trc:v', 'smpte2084', '-color_range:v', 'tv'
)
$pqParams = 'log-level=error:colorprim=bt2020:transfer=smpte2084:colormatrix=bt2020nc'
$hdr10 = 'hdr10=1:master-display=G(13250,34500)B(7500,3000)R(34000,16000)WP(15635,16450)L(10000000,50):max-cll=1000,400'

$srt = Join-Path $work 'fixtures/sub.srt'
$caption = "1`r`n00:00:00,050 --> 00:00:00,800`r`nGrüße aus Berlin!`r`n"
[System.IO.File]::WriteAllText($srt, $caption, [System.Text.UTF8Encoding]::new($false))
$subs = @('-f', 'srt', '-i', $srt)
$mapWithSubs = @('-map', '0:v:0', '-map', '1:a:0', '-map', '2:s:0', '-metadata:s:s:0', 'language=deu')

# Die Namen mit Leerzeichen, Umlauten und Sonderzeichen sind Teil der Tests.
New-VideoFixture 'fixtures/Kompatibel.mp4' ($video + $mono + $avc + $aac)
New-VideoFixture 'fixtures/Video VP9.webm' ($video + $mono + @(
    '-c:v', 'libvpx-vp9', '-deadline', 'realtime', '-cpu-used', '7', '-b:v', '350k',
    '-c:a', 'libopus', '-ac', '2'
))
New-VideoFixture 'fixtures/Bär & Löwe [DE].mkv' ($video + $six + $mono + $subs + $avc + @(
    '-map', '0:v:0', '-map', '1:a:0', '-map', '2:a:0', '-map', '3:s:0',
    '-c:a:0', 'ac3', '-b:a:0', '384k', '-c:a:1', 'aac', '-ac:a:1', '2', '-b:a:1', '128k',
    '-c:s', 'srt', '-metadata:s:a:0', 'language=eng', '-metadata:s:a:1', 'language=deu',
    '-metadata:s:s:0', 'language=deu', '-disposition:a:0', 'default', '-disposition:a:1', '0'
))
New-VideoFixture 'fixtures/HEVC PQ.mkv' ($video + $mono + $hevc + $pq + @(
    '-x265-params', "pools=1:$pqParams", '-c:a', 'ac3', '-b:a', '192k', '-ac', '2'
))

# Unveränderte Tonspuren und Untertitel neben einzelnen umzuwandelnden Spuren.
New-VideoFixture 'smartfixtures/AVC-Mono.mp4' ($video + $mono + $avc + @('-c:a', 'aac', '-ac', '1', '-b:a', '80k'))
New-VideoFixture 'smartfixtures/AVC-MP3.mkv' ($video + $mono + $avc + @('-c:a', 'libmp3lame', '-ac', '2', '-b:a', '160k'))
New-VideoFixture 'smartfixtures/HEVC-AAC51.mkv' ($video + $six + $hevc + @(
    '-x265-params', 'pools=1:log-level=error', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '384k'
))
New-VideoFixture 'smartfixtures/AVC-AAC-SRT.mkv' ($video + $mono + $subs + $mapWithSubs + $avc + $aac + @('-c:s', 'srt'))
New-VideoFixture 'smartfixtures/AVC-EAC3-UT.mp4' ($video + $six + $subs + $mapWithSubs + $avc + @(
    '-c:a', 'eac3', '-b:a', '384k', '-c:s', 'mov_text'
))
New-VideoFixture 'smartfixtures/AVC-DTS-AC3-FLAC.mkv' ($video + $six + $avc + @(
    '-map', '0:v:0', '-map', '1:a:0', '-map', '1:a:0', '-map', '1:a:0',
    '-c:a:0', 'dca', '-strict:a:0', '-2', '-b:a:0', '768k', '-c:a:1', 'ac3', '-b:a:1', '384k',
    '-c:a:2', 'flac', '-sample_fmt:a:2', 's16',
    '-metadata:s:a:0', 'language=eng', '-metadata:s:a:1', 'language=deu', '-metadata:s:a:2', 'language=fra',
    '-disposition:a:0', '0', '-disposition:a:1', 'default', '-disposition:a:2', '0'
))
$uhd = @('-f', 'lavfi', '-i', 'color=c=gray:size=3840x2160:rate=24:duration=1,drawbox=x=360:y=500:w=2380:h=1280:color=yellow:t=25')
New-VideoFixture 'smartfixtures/UHD-HDR10-AC3-AAC.mkv' ($uhd + $six + $hevc + $pq + @(
    '-x265-params', "pools=3:${pqParams}:$hdr10", '-map', '0:v:0', '-map', '1:a:0', '-map', '1:a:0',
    '-c:a:0', 'ac3', '-b:a:0', '384k', '-c:a:1', 'aac', '-b:a:1', '384k',
    '-metadata:s:a:0', 'language=deu', '-metadata:s:a:1', 'language=eng',
    '-disposition:a:0', 'default', '-disposition:a:1', '0'
))

# Skalierung, Bildrate, fehlende Farbangaben und AVI-Zeitstempel.
New-VideoFixture 'edge/Big.mp4' ($uhd + $mono + $avc + $aac)
New-VideoFixture 'edge/Fast.mp4' (@('-f', 'lavfi', '-i', 'testsrc2=size=480x270:rate=120:duration=1') + $mono + $avc + $aac)
New-VideoFixture 'edge/more/PQunmarked.mkv' ($video + $hevc + @(
    '-x265-params', 'pools=1:log-level=error:transfer=smpte2084', '-pix_fmt', 'yuv420p10le'
))
New-VideoFixture 'edge/more/X264.avi' ($video + $mono + $avc + @(
    '-bf', '3', '-c:a', 'libmp3lame', '-ac', '2', '-b:a', '128k'
))

# Mehr als 30 Sekunden für die Testkopie, Fortschrittsanzeige und Abbruch.
New-VideoFixture 'long-DTS.mkv' (@(
    '-f', 'lavfi', '-i', 'testsrc2=size=320x180:rate=25:duration=36',
    '-f', 'lavfi', '-i', ($surround.Replace(':d=1:', ':d=36:'))
) + $avc + @('-c:a', 'dca', '-strict:a', '-2', '-b:a', '768k'))
