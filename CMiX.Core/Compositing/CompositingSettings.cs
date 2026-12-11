// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Shaders;

namespace CMiX.Core.Compositing
{
    public class CompositingSettings : ControlBase
    {
        public CompositingSettings(PartFactory parts)
        {
            Opacity = parts.Value<float>();
            BackgroundColor = parts.Value<string>();
            BlendMode = parts.Value<BlendMode>();
        }

        public GenericValue<float> Opacity { get; set; }
        public GenericValue<string> BackgroundColor { get; set; }
        public GenericValue<BlendMode> BlendMode { get; set; }
    }
}
