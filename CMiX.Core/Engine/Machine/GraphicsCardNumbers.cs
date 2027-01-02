// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Engine.Machine;

// The load of the whole card, for all programs. The memory is in bytes.
internal sealed record GraphicsCardNumbers(double GpuPercent, long VramUsed, long VramTotal);
