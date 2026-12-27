// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Rendering.Lights;

public class LightSettings : ControlBase
{
    public LightSettings(PartFactory parts)
    {
        Color = parts.Value<string>();
        ShowHelper = parts.Value<bool>();
        Radius = parts.Value<float>();
        Angle = parts.Value<float>();
        Softness = parts.Value<float>();
        Intensity = parts.Value<float>();
        Type = parts.Value<LightType>();

        Type.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(GenericValue<LightType>.Value))
                OnPropertyChanged(nameof(CanShowHelper));
        };
    }

    public GenericValue<LightType> Type { get; set; }
    public GenericValue<bool> ShowHelper { get; set; }
    public GenericValue<string> Color { get; set; }
    public GenericValue<float> Radius { get; set; }
    public GenericValue<float> Angle { get; set; }
    public GenericValue<float> Softness { get; set; }
    public GenericValue<float> Intensity { get; set; }

    // False for a light with no place.
    public bool CanShowHelper => Type.Value != LightType.AmbientLight;
}
