// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.ViewModels
{
    // The editor of the item that is selected in the tree.
    public sealed class InspectorPanelChoice : PanelChoice
    {
        public InspectorPanelChoice() : base(key: "Inspector", name: "Inspector", iconKey: "Inspector") { }
    }
}
