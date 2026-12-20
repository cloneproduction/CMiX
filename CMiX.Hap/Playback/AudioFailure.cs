// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// A block of PCM frames that the reader did not read, as a block that goes past the end of the file.
internal sealed record AudioFailure(long FirstPcmFrame, int PcmFrameCount);
