// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// What the reader thread did, for the main thread. ErrorMessage is empty until the loop stops on an exception.
internal sealed record ReaderReport(
    long FramesDecoded,
    long FramesFailed,
    double LastDecodeMilliseconds,
    FrameFailure? LastFailure,
    FrameFailure? FirstFailure,
    string ErrorMessage)
{
    public static ReaderReport Empty() => new(0, 0, 0, null, null, string.Empty);

    public bool HasError => ErrorMessage.Length > 0;
}
