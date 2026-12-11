// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Materials
{
    public partial class Material : ControlBase
    {
        public Material(PartFactory parts)
        {
            MaterialSettings = parts.Make<MaterialSettings>();
        }

        public MaterialSettings MaterialSettings { get; set; }

        [ObservableProperty]
        private bool isExpanded = true;
    }
}
