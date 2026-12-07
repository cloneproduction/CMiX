// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.ViewModels
{
    // The data of the project: the output mappings and the Redis addresses.
    public sealed class SettingsPanelChoice : PanelChoice
    {
        public SettingsPanelChoice() : base(key: "Settings", name: "Project", iconKey: "Settings") { }
    }
}
