// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Transformation
{
    public class Transform2D : ControlBase
    {
        public Transform2D(GenericValue<float> uniformScale, 
                           Vector2 translate, 
                           Vector2 scale, 
                           GenericValue<float> rotate)
        {
            UniformScale = uniformScale;
            Translate = translate;
            Scale = scale;
            Rotate = rotate;
        }

        public GenericValue<float> UniformScale { get; set; }
        public Vector2 Translate { get; set; }
        public Vector2 Scale { get; set; }
        public GenericValue<float> Rotate { get; set; }
    }
}
