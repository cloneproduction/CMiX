// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Tests.Support;

// One packet line of a packet table, as ffprobe gives it. Pts and Duration are in ticks of the time base of the stream.
internal sealed record FixturePacket(int StreamIndex, long Pts, long Duration, long Position, int Size);
