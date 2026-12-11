// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Rendering.Lights
{
    public class LightSettings : ControlBase
    {
        public LightSettings(PartFactory parts)
        {
            LightColor = parts.Value<string>();
            LightHelper = parts.Value<bool>();
            Position = parts.Make<Vector3>();
            Target = parts.Make<Vector3>();
            Radius = parts.Value<float>();
            Angle = parts.Value<float>();
            Softness = parts.Value<float>();
            Intensity = parts.Value<float>();
            LightTypeSelector = parts.Value<LightType>();
        }

        public GenericValue<LightType> LightTypeSelector { get; set; }
        public GenericValue<bool> LightHelper { get; set; }
        public GenericValue<string> LightColor { get; set; }
        public Vector3 Position { get; set; }
        public Vector3 Target { get; set; }
        public GenericValue<float> Radius { get; set; }
        public GenericValue<float> Angle { get; set; }
        public GenericValue<float> Softness { get; set; }
        public GenericValue<float> Intensity { get; set; }
    }
}
