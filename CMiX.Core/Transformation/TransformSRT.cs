// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Transformation
{
    public partial class TransformSRT : ControlBase
    {
        public TransformSRT(GenericValue<float> uniform,
                            Vector3 scale,
                            Vector3 translate,
                            Vector3 rotation)
        {
            Uniform = uniform;
            Scale = scale;
            Translate = translate;
            Rotation = rotation;
            isExpanded = true;
        }

        public GenericValue<float> Uniform { get; set; }
        public Vector3 Scale { get; set; }
        public Vector3 Translate { get; set; }
        public Vector3 Rotation { get; set; }

        [ObservableProperty]
        private bool isExpanded = true;
    }
}
