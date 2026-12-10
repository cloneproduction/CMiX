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
    [FilterCategory(FilterCategory.Rendering)]
    public partial class Convolution : TextureFilterBase
    {
        public Convolution(PrefabService prefabService,
                           ModulatableVector3 row0,
                           ModulatableVector3 row1,
                           ModulatableVector3 row2,
                           ModulatableValue<float> radius,
                           ModulatableValue<float> bias,
                           ModulatableValue<float> mip,
                           ModulatableValue<float> normalize,
                           Blend blend,
                           Transform2D transform2D,
                           GenericValue<SampleMode> sampleMode,
                           SamplerState samplerState,
                           ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Row0 = row0;
            Row1 = row1;
            Row2 = row2;
            Bindables = new List<ModulatableValue<float>>
            {
                radius, bias, mip, normalize,
                row0.X, row0.Y, row0.Z,
                row1.X, row1.Y, row1.Z,
                row2.X, row2.Y, row2.Z
            };
            Row0.Labeled(nameof(Row0));
            Row1.Labeled(nameof(Row1));
            Row2.Labeled(nameof(Row2));
            Radius.Labeled(nameof(Radius));
            Bias.Labeled(nameof(Bias));
            Mip.Labeled(nameof(Mip));
            Normalize.Labeled(nameof(Normalize));
        }

        public ModulatableVector3 Row0 { get; }
        public ModulatableVector3 Row1 { get; }
        public ModulatableVector3 Row2 { get; }
        public ModulatableValue<float> Radius => Bindables[0];
        public ModulatableValue<float> Bias => Bindables[1];
        public ModulatableValue<float> Mip => Bindables[2];
        public ModulatableValue<float> Normalize => Bindables[3];

        [ObservableProperty]
        private bool fineIsExpanded;
    }
}
