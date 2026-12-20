// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;
using CMiX.Hap.Mov;

namespace CMiX.Hap.Playback;

// The audio parts of an open clip: the PCM track, the reader of the reader thread, and the renderer of the audio thread.
// ShiftFrames moves the sound against the picture, in audio frames: the start delay of the video minus the start delay
// of the audio.
internal sealed record ClipAudio(
    MovTrack<AudioDescription> Track, PcmFormat Format, ClipAudioReader Reader, AudioRenderer Renderer,
    double ShiftFrames)
{
    public static ClipAudio Create(
        ClipFile file, MovTrack<AudioDescription> track, PcmFormat format, double shiftFrames, long videoFrameAudioFrames,
        TimeProvider time)
    {
        var ring = SampleRing.ForOneSecond(format.ChannelCount, format.SampleRate);
        var reader = new ClipAudioReader(file, track.SampleTable, format, ring);
        var renderer = new AudioRenderer(
            ring, format.SampleRate, track.SampleTable.SampleCount, videoFrameAudioFrames, time);
        return new ClipAudio(track, format, reader, renderer, shiftFrames);
    }
}
