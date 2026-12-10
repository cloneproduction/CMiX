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
    [FilterCategory(FilterCategory.Stylize)]
    public partial class CRT : TextureFilterBase
    {
        public CRT(PrefabService prefabService,
                   ModulatableValue<float> size,
                   ModulatableValue<float> pixelSharpness,
                   ModulatableValue<float> lineSharpness,
                   ModulatableValue<float> maskDark,
                   ModulatableValue<float> maskLight,
                   ModulatableVector2 warp,
                   Blend blend,
                   Transform2D transform2D,
                   GenericValue<SampleMode> sampleMode,
                   SamplerState samplerState,
                   ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Warp = warp;
            Bindables = new List<ModulatableValue<float>> { size, pixelSharpness, lineSharpness, maskDark, maskLight, warp.X, warp.Y };
            Size.Labeled(nameof(Size));
            PixelSharpness.Labeled(nameof(PixelSharpness));
            LineSharpness.Labeled(nameof(LineSharpness));
            MaskDark.Labeled(nameof(MaskDark));
            MaskLight.Labeled(nameof(MaskLight));
            Warp.Labeled(nameof(Warp));
        }

        public ModulatableValue<float> Size => Bindables[0];
        public ModulatableValue<float> PixelSharpness => Bindables[1];
        public ModulatableValue<float> LineSharpness => Bindables[2];
        public ModulatableValue<float> MaskDark => Bindables[3];
        public ModulatableValue<float> MaskLight => Bindables[4];
        public ModulatableVector2 Warp { get; }

        [ObservableProperty]
        private bool maskIsExpanded;
    }
}
