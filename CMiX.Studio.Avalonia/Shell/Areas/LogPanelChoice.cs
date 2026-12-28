// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Shell.Areas;

// The log of the session.
public sealed class LogPanelChoice : PanelChoice
{
    public LogPanelChoice() : base(key: "Log", name: "Log", iconKey: "Info") { }

    public override bool TakesKeysFromPointer => false;
}
