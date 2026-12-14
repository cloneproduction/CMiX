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
    public partial class ColorMatrix : TextureFilterBase
    {
        public ColorMatrix(PartFactory parts) : base(parts)
        {
            Space = parts.Value<ColorSpace>().Labeled(nameof(Space));
            Translate = parts.Make<ModulatableVector4>().Labeled(nameof(Translate));
            Rotation = parts.Make<ModulatableVector3>().Labeled(nameof(Rotation));
            Scale = parts.Make<ModulatableVector4>().Labeled(nameof(Scale));
            Clip = parts.Modulatable<float>().Labeled(nameof(Clip));

            // The order of the shader pins.
            Bindables = new()
            {
                Clip,
                Translate.X, Translate.Y, Translate.Z, Translate.W,
                Rotation.X, Rotation.Y, Rotation.Z,
                Scale.X, Scale.Y, Scale.Z, Scale.W
            };
        }

        public GenericValue<ColorSpace> Space { get; set; }
        public ModulatableVector4 Translate { get; }
        public ModulatableVector3 Rotation { get; }
        public ModulatableVector4 Scale { get; }
        public ModulatableValue<float> Clip { get; }

        [ObservableProperty]
        private bool transformIsExpanded;
    }
}
