// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public partial class Lomograph : TextureFilterBase
    {
        public Lomograph(PrefabService prefabService,
                         GenericValue<LomographKind> kind,
                         ModulatableValue<float> effect,
                         ModulatableValue<float> color,
                         ModulatableValue<float> contrast,
                         ModulatableValue<float> level,
                         ModulatableValue<float> vignetteStart,
                         ModulatableValue<float> vignetteAmount,
                         ModulatableValue<float> vignetteDodge,
                         ModulatableValue<int> iterations,
                         Blend blend,
                         Transform2D transform2D,
                         GenericValue<SampleMode> sampleMode,
                         SamplerState samplerState,
                         ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Kind = kind;
            Iterations = iterations;
            Bindables = new List<ModulatableValue<float>> { effect, color, contrast, level, vignetteStart, vignetteAmount, vignetteDodge };
            BindableIntegers = new() { Iterations };
            Kind.Labeled(nameof(Kind));
            Effect.Labeled(nameof(Effect));
            Color.Labeled(nameof(Color));
            Contrast.Labeled(nameof(Contrast));
            Level.Labeled(nameof(Level));
            VignetteStart.Labeled(nameof(VignetteStart));
            VignetteAmount.Labeled(nameof(VignetteAmount));
            VignetteDodge.Labeled(nameof(VignetteDodge));
            Iterations.Labeled(nameof(Iterations));
        }

        public GenericValue<LomographKind> Kind { get; set; }
        public ModulatableValue<float> Effect => Bindables[0];
        public ModulatableValue<float> Color => Bindables[1];
        public ModulatableValue<float> Contrast => Bindables[2];
        public ModulatableValue<float> Level => Bindables[3];
        public ModulatableValue<float> VignetteStart => Bindables[4];
        public ModulatableValue<float> VignetteAmount => Bindables[5];
        public ModulatableValue<float> VignetteDodge => Bindables[6];
        public ModulatableValue<int> Iterations { get; set; }

        [ObservableProperty]
        private bool vignetteIsExpanded;
    }
}
