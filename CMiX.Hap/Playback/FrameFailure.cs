// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;

namespace CMiX.Hap.Playback;

// A frame that the reader did not decode. A sample that goes past the end of the file gives Truncated.
internal sealed record FrameFailure(long Frame, HapDecodeError Error);
