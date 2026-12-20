// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// One chunk of a track: its file offset, the index of its first sample and its sample count.
internal readonly record struct SampleChunk(long Offset, long FirstSample, int SampleCount);
