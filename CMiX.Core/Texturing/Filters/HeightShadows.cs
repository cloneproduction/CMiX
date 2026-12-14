// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Rendering)]
    public partial class HeightShadows : TextureFilterBase
    {
        public HeightShadows(PartFactory parts) : base(parts)
        {
            Read = parts.Value<Read>().Labeled(nameof(Read));
            Height = parts.Modulatable<float>().Labeled(nameof(Height));
            Direction = parts.Make<ModulatableVector3>().Labeled(nameof(Direction));
            DotTolerance = parts.Modulatable<float>().Labeled(nameof(DotTolerance));
            RayJitter = parts.Modulatable<float>().Labeled(nameof(RayJitter));
            RayLength = parts.Modulatable<float>().Labeled(nameof(RayLength));
            Fade = parts.Modulatable<float>().Labeled(nameof(Fade));
            Falloff = parts.Modulatable<float>().Labeled(nameof(Falloff));
            Blur = parts.Modulatable<float>().Labeled(nameof(Blur));
            BlurPower = parts.Modulatable<float>().Labeled(nameof(BlurPower));
            Sharpness = parts.Modulatable<float>().Labeled(nameof(Sharpness));
            Opacity = parts.Modulatable<float>().Labeled(nameof(Opacity));
            Color = parts.Value<string>().Labeled(nameof(Color));

            // The order of the shader pins.
            Bindables = new()
            {
                Height, DotTolerance, RayJitter, RayLength, Fade, Falloff, Blur, BlurPower, Sharpness, Opacity,
                Direction.X, Direction.Y, Direction.Z,
            };
            Colors = new() { Color };
        }

        public GenericValue<Read> Read { get; set; }
        public ModulatableValue<float> Height { get; }
        public ModulatableVector3 Direction { get; }
        public ModulatableValue<float> DotTolerance { get; }
        public ModulatableValue<float> RayJitter { get; }
        public ModulatableValue<float> RayLength { get; }
        public ModulatableValue<float> Fade { get; }
        public ModulatableValue<float> Falloff { get; }
        public ModulatableValue<float> Blur { get; }
        public ModulatableValue<float> BlurPower { get; }
        public ModulatableValue<float> Sharpness { get; }
        public ModulatableValue<float> Opacity { get; }
        public GenericValue<string> Color { get; set; }

        [ObservableProperty]
        private bool blurIsExpanded;
    }
}
