# SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
# SPDX-License-Identifier: LGPL-3.0-or-later

# Makes the test clips and their packet tables with ffmpeg and ffprobe.
# Run it from any folder: .\make-fixtures.ps1. It writes into the folder of the script.
# Every clip has 10 video frames of 64 x 64 at 30 fps. The audio lasts as long as the video.
# The audio is a sine of 440 Hz with a beep of 1760 Hz in the first 40 ms. Channel n has the gain 1/(n+1).

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$picture = 'testsrc2=size=64x64:rate=30'
$pictureAlpha = "testsrc2=size=64x64:rate=30,format=rgba,geq=r='r(X,Y)':g='g(X,Y)':b='b(X,Y)':a='X*4'"

function Get-Sine([int] $rate) {
    return "sine=frequency=440:beep_factor=4:sample_rate=$rate"
}

function Get-AudioFilter([string] $layout, [int] $rate) {
    $channels = @{ 'mono' = 1; 'stereo' = 2; '5.1' = 6 }[$layout]
    $gains = for ($n = 0; $n -lt $channels; $n++) { "c$n=$([math]::Round(1 / ($n + 1), 4))*c0" }
    $samples = $rate / 3
    return "pan=$layout|$($gains -join '|'),atrim=end_sample=$samples"
}

function Write-PacketTable([string] $name) {
    & ffprobe -v error -show_entries 'stream=index,codec_type,codec_name,codec_tag_string,time_base,sample_rate,channels:packet=stream_index,pts,duration,pos,size' -of compact -o "$name.packets.txt" "$name.mov"
    if ($LASTEXITCODE -ne 0) { throw "ffprobe failed on $name.mov" }
}

# Writes one clip. $hap holds the options of the Hap encoder. $audio holds the audio codec, or nothing for no audio.
function New-Fixture([string] $name, [string] $source, [string[]] $hap, [string] $audio, [string] $layout = 'stereo', [int] $rate = 48000) {
    $arguments = @('-hide_banner', '-loglevel', 'error', '-y', '-fflags', '+bitexact', '-f', 'lavfi', '-i', $source)
    if ($audio) {
        $arguments += @('-f', 'lavfi', '-i', (Get-Sine $rate), '-af', (Get-AudioFilter $layout $rate), '-c:a', $audio, '-flags:a', '+bitexact')
    }
    $arguments += @('-frames:v', '10', '-c:v', 'hap') + $hap + @('-flags:v', '+bitexact', "$name.mov")
    & ffmpeg @arguments
    if ($LASTEXITCODE -ne 0) { throw "ffmpeg failed on $name.mov" }
    Write-PacketTable $name
}

# Hap with Snappy, PCM 16 bit little endian (sowt), stereo, 48 kHz.
New-Fixture 'hap' $picture @() 'pcm_s16le'
# Hap with no second-stage compressor.
New-Fixture 'hap-nosnappy' $picture @('-compressor', 'none') 'pcm_s16le'
# Hap Alpha. The alpha goes from 0 at the left edge to 252 at the right edge. No audio.
New-Fixture 'hap-alpha' $pictureAlpha @('-format', 'hap_alpha') ''
# Hap Q, PCM 24 bit little endian (in24 with enda 1).
New-Fixture 'hapq' $picture @('-format', 'hap_q') 'pcm_s24le'
# Hap Q in 4 chunks.
New-Fixture 'hapq-chunks4' $picture @('-format', 'hap_q', '-chunks', '4') 'pcm_s16le'
# Hap with no audio track.
New-Fixture 'hap-noaudio' $picture @() ''
# Hap with 1 audio channel.
New-Fixture 'hap-mono' $picture @() 'pcm_s16le' 'mono'
# Hap with 6 audio channels.
New-Fixture 'hap-6ch' $picture @() 'pcm_s16le' '5.1'
# Hap with audio at 44.1 kHz.
New-Fixture 'hap-44100' $picture @() 'pcm_s16le' 'stereo' 44100
# Hap with AAC audio. The AAC track has an edit list that starts at media time 1024.
New-Fixture 'hap-aac' $picture @() 'aac'

# One clip per PCM codec that ffmpeg writes into mov. Each file has the name of its codec.
# ffmpeg refuses pcm_s64be, pcm_u16le, pcm_u16be, pcm_u24le, pcm_u32le and the planar codecs in mov.
# ffmpeg writes pcm_s64le with the broken tag 'ms\0\1', so it is not here.
$pcmCodecs = @(
    'pcm_s16le',  # sowt, 16 bit
    'pcm_s16be',  # twos, 16 bit
    'pcm_s8',     # sowt, 8 bit signed
    'pcm_u8',     # raw, 8 bit unsigned
    'pcm_s24le',  # in24, enda 1
    'pcm_s24be',  # in24, enda 0
    'pcm_s32le',  # in32, enda 1
    'pcm_s32be',  # in32, enda 0
    'pcm_f32le',  # fl32, enda 1
    'pcm_f32be',  # fl32, enda 0
    'pcm_f64le',  # fl64, enda 1
    'pcm_f64be',  # fl64, enda 0
    'pcm_alaw',   # alaw, 8 bit A-law
    'pcm_mulaw'   # ulaw, 8 bit mu-law
)
foreach ($codec in $pcmCodecs) {
    New-Fixture $codec $picture @() $codec
}
