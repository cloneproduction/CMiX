// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public partial class Lomograph : TextureFilterBase
    {
        public Lomograph(PartFactory parts) : base(parts)
        {
            Kind = parts.Value<LomographKind>().Labeled(nameof(Kind));
            Effect = parts.Modulatable<float>().Labeled(nameof(Effect));
            Color = parts.Modulatable<float>().Labeled(nameof(Color));
            Contrast = parts.Modulatable<float>().Labeled(nameof(Contrast));
            Level = parts.Modulatable<float>().Labeled(nameof(Level));
            VignetteStart = parts.Modulatable<float>().Labeled(nameof(VignetteStart));
            VignetteAmount = parts.Modulatable<float>().Labeled(nameof(VignetteAmount));
            VignetteDodge = parts.Modulatable<float>().Labeled(nameof(VignetteDodge));
            Iterations = parts.Modulatable<int>().Labeled(nameof(Iterations));

            // The order of the shader pins.
            Bindables = new() { Effect, Color, Contrast, Level, VignetteStart, VignetteAmount, VignetteDodge };
            BindableIntegers = new() { Iterations };
        }

        public GenericValue<LomographKind> Kind { get; set; }
        public ModulatableValue<float> Effect { get; }
        public ModulatableValue<float> Color { get; }
        public ModulatableValue<float> Contrast { get; }
        public ModulatableValue<float> Level { get; }
        public ModulatableValue<float> VignetteStart { get; }
        public ModulatableValue<float> VignetteAmount { get; }
        public ModulatableValue<float> VignetteDodge { get; }
        public ModulatableValue<int> Iterations { get; set; }

        [ObservableProperty]
        private bool vignetteIsExpanded;
    }
}
