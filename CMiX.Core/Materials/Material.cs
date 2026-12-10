// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Materials
{
    public partial class Material : ControlBase
    {
        public Material(MaterialSettings materialSettings)
        {
            MaterialSettings = materialSettings;
        }

        public MaterialSettings MaterialSettings { get; set; }

        [ObservableProperty]
        private bool isExpanded = true;
    }
}
