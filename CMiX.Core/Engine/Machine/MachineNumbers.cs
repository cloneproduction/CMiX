// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Engine.Machine;

// The load of this machine. The memory is in bytes. A number is null when it cannot be read.
internal sealed record MachineNumbers(double? GpuPercent, long? VramUsed, long? VramTotal, double? CpuPercent);
