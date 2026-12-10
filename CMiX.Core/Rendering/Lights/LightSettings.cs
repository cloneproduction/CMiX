// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Rendering.Lights
{
    public class LightSettings : ControlBase
    {
        public LightSettings(GenericValue<string> lightColor, 
                             Vector3 position, 
                             Vector3 target, 
                             GenericValue<float> radius, 
                             GenericValue<float> angle, 
                             GenericValue<float> softness, 
                             GenericValue<float> intensity,
                             GenericValue<bool> lightHelper,
                             GenericValue<LightType> lightTypeSelector) 
        {
            LightColor = lightColor;
            LightHelper = lightHelper;
            Position = position;
            Target = target;
            Radius = radius;
            Angle = angle;
            Softness = softness;
            Intensity = intensity;
            LightTypeSelector = lightTypeSelector;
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
