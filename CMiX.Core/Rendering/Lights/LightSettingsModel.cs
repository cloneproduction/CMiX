// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Rendering.Lights;

public record LightSettingsModel : IControlModel
{
    public GenericValueModel<LightType> Type { get; set; } = new(LightType.AmbientLight);
    public GenericValueModel<string> Color { get; set; } = new("#FFFFFFFF");
    public GenericValueModel<float> Radius { get; set; } = new(5.0f);
    public GenericValueModel<bool> ShowHelper { get; set; } = new(false);
    public GenericValueModel<float> Angle { get; set; } = new(0.25f);
    public GenericValueModel<float> Softness { get; set; } = new(0.01f);
    public GenericValueModel<float> Intensity { get; set; } = new(1.0f);
}
