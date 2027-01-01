// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;

namespace CMiX.Studio.Avalonia.Shell.Settings;

public sealed class RecentProjectSettings
{
    public string Path { get; set; } = "";

    public DateTimeOffset OpenedAt { get; set; }
}
