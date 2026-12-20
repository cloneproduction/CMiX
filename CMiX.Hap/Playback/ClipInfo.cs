// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;

namespace CMiX.Hap.Playback;

// The facts of an opened clip. FramesPerSecond is the frame count divided by the duration of the video track.
// A clip with no audio that plays has AudioSampleRate 0 and AudioChannelCount 0.
public sealed record ClipInfo(
    long FrameCount,
    double FramesPerSecond,
    double DurationSeconds,
    int Width,
    int Height,
    HapType Type,
    bool HasAudio,
    double AudioSampleRate,
    int AudioChannelCount);
