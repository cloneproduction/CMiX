// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Rendering.Lights;

public partial class LightEntity : ItemModifiable
{
    public LightEntity(PartFactory parts) : base(parts)
    {
        TransformSRT = parts.Make<TransformSRT>();
        Settings = parts.Make<LightSettings>();
    }

    public LightSettings Settings { get; set; }
    public TransformSRT TransformSRT { get; set; }

    [ObservableProperty]
    private bool transformSRTIsExpanded = true;

    [ObservableProperty]
    private bool settingsIsExpanded = true;
}
