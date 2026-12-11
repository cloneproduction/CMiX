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
            Row0 = parts.Make<ModulatableVector4>().Labeled(nameof(Row0));
            Row1 = parts.Make<ModulatableVector4>().Labeled(nameof(Row1));
            Row2 = parts.Make<ModulatableVector4>().Labeled(nameof(Row2));
            Row3 = parts.Make<ModulatableVector4>().Labeled(nameof(Row3));
            Offset = parts.Make<ModulatableVector4>().Labeled(nameof(Offset));
            Clip = parts.Modulatable<float>().Labeled(nameof(Clip));

            // The order of the shader pins.
            Bindables = new()
            {
                Clip,
                Row0.X, Row0.Y, Row0.Z, Row0.W,
                Row1.X, Row1.Y, Row1.Z, Row1.W,
                Row2.X, Row2.Y, Row2.Z, Row2.W,
                Row3.X, Row3.Y, Row3.Z, Row3.W,
                Offset.X, Offset.Y, Offset.Z, Offset.W
            };
        }

        public GenericValue<ColorSpace> Space { get; set; }
        public ModulatableVector4 Row0 { get; }
        public ModulatableVector4 Row1 { get; }
        public ModulatableVector4 Row2 { get; }
        public ModulatableVector4 Row3 { get; }
        public ModulatableVector4 Offset { get; }
        public ModulatableValue<float> Clip { get; }

        [ObservableProperty]
        private bool matrixIsExpanded;
    }
}
