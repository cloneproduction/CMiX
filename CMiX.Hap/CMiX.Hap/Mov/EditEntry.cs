// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// One edit of the elst atom. SegmentDuration is in ticks of the movie. MediaTime is in ticks of the track,
// -1 for an empty edit. MediaRate is 1 for normal playback.
internal readonly record struct EditEntry(long SegmentDuration, long MediaTime, double MediaRate);
