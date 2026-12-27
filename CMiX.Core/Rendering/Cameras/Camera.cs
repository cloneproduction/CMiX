// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Rendering.Cameras;

public partial class Camera : ItemModifiable
{
    public Camera(PartFactory parts) : base(parts)
    {
        Settings = parts.Make<CameraSettings>();
    }

    public CameraSettings Settings { get; set; }

    [ObservableProperty]
    private bool settingsIsExpanded = true;
}
