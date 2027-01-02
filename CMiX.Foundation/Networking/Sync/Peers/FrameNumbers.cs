// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Foundation.Networking.Sync.Peers;

// The numbers of one period of FrameTimes. SlowestFrame is in milliseconds. Both are null before the first period ends.
public sealed record FrameNumbers(double? FramesPerSecond, double? SlowestFrame);
