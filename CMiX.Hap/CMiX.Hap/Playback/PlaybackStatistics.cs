// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// The counts of the open clip. FramesLate counts the updates in which the frame to show was not decoded yet.
// LastDecodeMilliseconds is the time of the last read and decode of one frame on the reader thread.
public sealed record PlaybackStatistics(
    long FramesDecoded,
    long FramesFailed,
    long FramesLate,
    double LastDecodeMilliseconds);
