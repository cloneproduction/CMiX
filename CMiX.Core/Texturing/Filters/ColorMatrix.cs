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
    public partial class ColorMatrix : TextureFilterBase
    {
        public ColorMatrix(PrefabService prefabService,
                           GenericValue<ColorSpace> space,
                           ModulatableVector4 row0,
                           ModulatableVector4 row1,
                           ModulatableVector4 row2,
                           ModulatableVector4 row3,
                           ModulatableVector4 offset,
                           ModulatableValue<float> clip,
                           Blend blend,
                           Transform2D transform2D,
                           GenericValue<SampleMode> sampleMode,
                           SamplerState samplerState,
                           ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Space = space;
            Row0 = row0;
            Row1 = row1;
            Row2 = row2;
            Row3 = row3;
            Offset = offset;
            Bindables = new List<ModulatableValue<float>>
            {
                clip,
                row0.X, row0.Y, row0.Z, row0.W,
                row1.X, row1.Y, row1.Z, row1.W,
                row2.X, row2.Y, row2.Z, row2.W,
                row3.X, row3.Y, row3.Z, row3.W,
                offset.X, offset.Y, offset.Z, offset.W
            };
            Integers = new() { new EnumPin<ColorSpace>(Space.Labeled(nameof(Space))) };
            Row0.Labeled(nameof(Row0));
            Row1.Labeled(nameof(Row1));
            Row2.Labeled(nameof(Row2));
            Row3.Labeled(nameof(Row3));
            Offset.Labeled(nameof(Offset));
            Clip.Labeled(nameof(Clip));
        }

        public GenericValue<ColorSpace> Space { get; set; }
        public ModulatableVector4 Row0 { get; }
        public ModulatableVector4 Row1 { get; }
        public ModulatableVector4 Row2 { get; }
        public ModulatableVector4 Row3 { get; }
        public ModulatableVector4 Offset { get; }
        public ModulatableValue<float> Clip => Bindables[0];

        [ObservableProperty]
        private bool matrixIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new ColorMatrixModel
            {
                Space = (GenericValueModel<ColorSpace>)Space.ToModel(),
                Row0 = (ModulatableVector4Model)Row0.ToModel(),
                Row1 = (ModulatableVector4Model)Row1.ToModel(),
                Row2 = (ModulatableVector4Model)Row2.ToModel(),
                Row3 = (ModulatableVector4Model)Row3.ToModel(),
                Offset = (ModulatableVector4Model)Offset.ToModel(),
                Clip = (ModulatableValueModel<float>)Clip.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (ColorMatrixModel)model;
            LoadBaseModel(m);
            Space.FromModel(m.Space);
            Row0.FromModel(m.Row0);
            Row1.FromModel(m.Row1);
            Row2.FromModel(m.Row2);
            Row3.FromModel(m.Row3);
            Offset.FromModel(m.Offset);
            Clip.FromModel(m.Clip);
        }
    }
}
