// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Rendering.Cameras
{
    public class CameraSettings : ControlBase
    {
        public CameraSettings(PartFactory parts)
        {
            Distance = parts.Value<float>();
            FOV = parts.Value<float>();
            Yaw = parts.Value<float>();
            Pitch = parts.Value<float>();
            Target = parts.Make<Vector3>();
            NearClip = parts.Value<float>();
            FarClip = parts.Value<float>();
            Projection = parts.Value<bool>();
            IsOrthographic = parts.Value<bool>();
            OrthographicSize = parts.Value<float>();
        }

        public GenericValue<float> FOV { get; set; }
        public GenericValue<float> Distance { get; set; }
        public GenericValue<float> Yaw { get; set; }
        public GenericValue<float> Pitch { get; set; }
        public Vector3 Target { get; set; }
        public GenericValue<float> NearClip { get; set; }
        public GenericValue<float> FarClip { get; set; }
        public GenericValue<bool> Projection { get; set; }
        public GenericValue<bool> IsOrthographic { get; set; }
        public GenericValue<float> OrthographicSize { get; set; }
    }
}
