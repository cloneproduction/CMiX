// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Shell.Networking;

// The columns that can sort the engines. The names of the numbers are the ones of EngineReport.
public enum EngineColumn
{
    Name,
    GpuPercent,
    VramUsed,
    CpuPercent,
    SlowestFrame,
    FramesPerSecond,
}
