// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing;

public partial class Texture : ControlBase
{
    public Texture(PartFactory parts)
    {
        DiffuseTexture = parts.Make<DiffuseTexture>();
        MaskTexture = parts.Make<MaskTexture>();
    }

    public DiffuseTexture DiffuseTexture { get; set; }
    public MaskTexture MaskTexture { get; set; }

    [ObservableProperty]
    private bool isExpanded = true;

    [ObservableProperty]
    private bool transformIsExpanded = true;
}
