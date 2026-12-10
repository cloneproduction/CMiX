// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Rendering
{
    public partial class LocalReflection : ControlBase
    {
        public LocalReflection(GenericValue<bool> isEnabled)
        {
            IsEnabled = isEnabled;
        }

        public GenericValue<bool> IsEnabled { get; set; }

        [ObservableProperty]
        private bool isExpanded = true;
    }
}
