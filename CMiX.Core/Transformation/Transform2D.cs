// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Transformation
{
    public class Transform2D : ControlBase
    {
        public Transform2D(PartFactory parts)
        {
            UniformScale = parts.Value<float>();
            Translate = parts.Make<Vector2>();
            Scale = parts.Make<Vector2>();
            Rotate = parts.Value<float>();
        }

        public GenericValue<float> UniformScale { get; set; }
        public Vector2 Translate { get; set; }
        public Vector2 Scale { get; set; }
        public GenericValue<float> Rotate { get; set; }
    }
}
