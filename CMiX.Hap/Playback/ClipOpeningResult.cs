// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// The result of the open task: the state, and the session of the clip when the status is Ready.
internal sealed record ClipOpeningResult(ClipState State, ClipSession? Session)
{
    public static ClipOpeningResult Failed(string message) => new(ClipState.Failed(message), null);
}
