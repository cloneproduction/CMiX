// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    [SourceCategory(SourceCategory.Shape)]
    public class Gradient : TextureSourceShaderBase
    {
        public Gradient(PartFactory parts) : base(parts)
        {
            From = parts.Value<string>();
            To = parts.Value<string>();
            Gamma = parts.Modulatable<float>().Labeled(nameof(Gamma));
            Horizontal = parts.Value<bool>();

            Bindables = new() { Gamma };
        }

        public GenericValue<string> From { get; set; }
        public GenericValue<string> To { get; set; }
        public ModulatableValue<float> Gamma { get; set; }
        public GenericValue<bool> Horizontal { get; set; }
    }
}
