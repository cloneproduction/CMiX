// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Rendering;

public partial class LocalReflection : ControlBase
{
    public LocalReflection(PartFactory parts)
    {
        IsEnabled = parts.Value<bool>();
    }

    public GenericValue<bool> IsEnabled { get; set; }

    [ObservableProperty]
    private bool isExpanded = true;
}
