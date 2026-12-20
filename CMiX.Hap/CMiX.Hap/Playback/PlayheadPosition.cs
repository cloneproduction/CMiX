// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// The frame that the playhead shows, and the place of the audio.
// Frame is NoFrame after the end in PlayOnceAndEject. MediaTicks is the folded position in ticks of the track.
// AudioDirection is 1 when the media plays forward, -1 when it plays backward, 0 when paused, at Speed 0 or ended.
public readonly record struct PlayheadPosition(long Frame, long MediaTicks, int AudioDirection, bool Ended)
{
    public const long NoFrame = -1;

    public bool HasFrame => Frame != NoFrame;
}
