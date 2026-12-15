// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Colors;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Sources
{
    [SourceCategory(SourceCategory.Shape)]
    public class Gradient : TextureSourceShaderBase
    {
        public Gradient(PartFactory parts) : base(parts)
        {
            Kind = parts.Value<GradientKind>().Labeled(nameof(Kind));
            Orientation = parts.Value<Orientation>().Labeled(nameof(Orientation));
            Flip = parts.Modulatable<float>().Labeled(nameof(Flip));
            Center = parts.Make<ModulatableVector2>().Labeled(nameof(Center));
            Radius = parts.Modulatable<float>().Labeled(nameof(Radius));
            Angle = parts.Modulatable<float>().Labeled(nameof(Angle));
            Gamma = parts.Modulatable<float>().Labeled(nameof(Gamma));
            Cycles = parts.Modulatable<float>().Labeled(nameof(Cycles));
            Phase = parts.Modulatable<float>().Labeled(nameof(Phase));
            Ramp = parts.Value<Ramp>().Labeled(nameof(Ramp));

            // The order of the shader pins.
            Bindables = new() { Flip, Center.X, Center.Y, Radius, Angle, Gamma, Cycles, Phase };
        }

        public GenericValue<GradientKind> Kind { get; set; }
        public GenericValue<Orientation> Orientation { get; set; }
        public ModulatableValue<float> Flip { get; }
        public ModulatableVector2 Center { get; }
        public ModulatableValue<float> Radius { get; }
        public ModulatableValue<float> Angle { get; }
        public ModulatableValue<float> Gamma { get; }
        public ModulatableValue<float> Cycles { get; }
        public ModulatableValue<float> Phase { get; }
        public GenericValue<Ramp> Ramp { get; set; }
    }
}
