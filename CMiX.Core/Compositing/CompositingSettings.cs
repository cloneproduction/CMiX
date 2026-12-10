// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Texturing;
using CMiX.Shaders;

namespace CMiX.Core.Compositing
{
    public class CompositingSettings : ControlBase, IBlendable
    {
        public CompositingSettings(GenericValue<float> opacity,
                                   GenericValue<string> backgroundColor, 
                                   GenericValue<BlendMode> blendMode) 
        {
            Opacity = opacity;
            BackgroundColor = backgroundColor;
            BlendMode = blendMode;
        }

        public GenericValue<float> Opacity { get; set; }
        public GenericValue<string> BackgroundColor { get; set; }
        public GenericValue<BlendMode> BlendMode { get; set; }
    }
}
