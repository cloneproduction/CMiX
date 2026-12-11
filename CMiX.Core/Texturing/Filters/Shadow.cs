// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Rendering)]
    public partial class Shadow : TextureFilterBase
    {
        public Shadow(PartFactory parts) : base(parts)
        {
            Opacity = parts.Modulatable<float>().Labeled(nameof(Opacity));
            Color = parts.Value<string>().Labeled(nameof(Color));
            Offset = parts.Modulatable<float>().Labeled(nameof(Offset));
            Angle = parts.Modulatable<float>().Labeled(nameof(Angle));
            Radius = parts.Modulatable<float>().Labeled(nameof(Radius));
            Samples = parts.Modulatable<int>().Labeled(nameof(Samples));
            Mip = parts.Modulatable<float>().Labeled(nameof(Mip));
            Extension = parts.Modulatable<float>().Labeled(nameof(Extension));

            // The order of the shader pins.
            Bindables = new() { Opacity, Offset, Angle, Radius, Mip, Extension };
            BindableIntegers = new() { Samples };
            Colors = new() { Color };
        }

        public ModulatableValue<float> Opacity { get; }
        public GenericValue<string> Color { get; set; }
        public ModulatableValue<float> Offset { get; }
        public ModulatableValue<float> Angle { get; }
        public ModulatableValue<float> Radius { get; }
        public ModulatableValue<int> Samples { get; set; }
        public ModulatableValue<float> Mip { get; }
        public ModulatableValue<float> Extension { get; }

        [ObservableProperty]
        private bool blurIsExpanded;
    }
}
