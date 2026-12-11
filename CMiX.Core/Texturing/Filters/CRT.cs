// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Stylize)]
    public partial class CRT : TextureFilterBase
    {
        public CRT(PartFactory parts) : base(parts)
        {
            Size = parts.Modulatable<float>().Labeled(nameof(Size));
            PixelSharpness = parts.Modulatable<float>().Labeled(nameof(PixelSharpness));
            LineSharpness = parts.Modulatable<float>().Labeled(nameof(LineSharpness));
            MaskDark = parts.Modulatable<float>().Labeled(nameof(MaskDark));
            MaskLight = parts.Modulatable<float>().Labeled(nameof(MaskLight));
            Warp = parts.Make<ModulatableVector2>().Labeled(nameof(Warp));

            // The order of the shader pins.
            Bindables = new() { Size, PixelSharpness, LineSharpness, MaskDark, MaskLight, Warp.X, Warp.Y };
        }

        public ModulatableValue<float> Size { get; }
        public ModulatableValue<float> PixelSharpness { get; }
        public ModulatableValue<float> LineSharpness { get; }
        public ModulatableValue<float> MaskDark { get; }
        public ModulatableValue<float> MaskLight { get; }
        public ModulatableVector2 Warp { get; }

        [ObservableProperty]
        private bool maskIsExpanded;
    }
}
