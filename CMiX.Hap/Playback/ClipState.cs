// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// The status of the player, its message and the facts of the clip. Message is empty when there is none.
// Info is null until the status is Ready. One reference holds the three, so a reader never sees a mix.
public sealed record ClipState(ClipStatus Status, string Message, ClipInfo? Info)
{
    public static ClipState Closed() => new(ClipStatus.Closed, string.Empty, null);

    public static ClipState Opening() => new(ClipStatus.Opening, string.Empty, null);

    public static ClipState Failed(string message) => new(ClipStatus.Error, message, null);

    // The status stays. The message names the first frame that the reader did not decode.
    internal ClipState WithDamagedFrame(long frame) =>
        this with { Message = $"Frame {frame} cannot be decoded: the file is damaged." };
}
