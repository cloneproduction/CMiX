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
    public partial class Mosaic : TextureFilterBase
    {
        public Mosaic(PrefabService prefabService,
                        ModulatableVector2 cellSize,
                        ModulatableValue<float> stagger,
                        ModulatableValue<float> gridAngle,
                        ModulatableValue<float> sides,
                        ModulatableValue<float> roundness,
                        ModulatableValue<float> star,
                        ModulatableValue<float> shapeStretch,
                        ModulatableValue<float> shapeAngle,
                        ModulatableValue<float> shapeSize,
                        ModulatableValue<float> edge,
                        ModulatableValue<float> edgeGlow,
                        GenericValue<Read> sizeBy,
                        ModulatableValue<float> sizeResponse,
                        GenericValue<string> background,
                        ModulatableValue<float> flatten,
                        ModulatableValue<float> jitter,
                        ModulatableValue<float> repeat,
                        ModulatableValue<float> mirror,
                        Blend blend,
                        Transform2D transform2D,
                        GenericValue<SampleMode> sampleMode,
                        SamplerState samplerState,
                        ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            CellSize = cellSize;
            SizeBy = sizeBy;
            Background = background;
            Bindables = new List<ModulatableValue<float>>
            {
                cellSize.X, cellSize.Y, stagger, gridAngle, sides, roundness, star, shapeStretch, shapeAngle,
                shapeSize, edge, edgeGlow, sizeResponse, flatten, jitter, repeat, mirror
            };
            Integers = new() { new EnumPin<Read>(SizeBy.Labeled(nameof(SizeBy))) };
            Colors = new() { Background.Labeled(nameof(Background)) };
            CellSize.Labeled(nameof(CellSize));
            Stagger.Labeled(nameof(Stagger));
            GridAngle.Labeled(nameof(GridAngle));
            Sides.Labeled(nameof(Sides));
            Roundness.Labeled(nameof(Roundness));
            Star.Labeled(nameof(Star));
            ShapeStretch.Labeled(nameof(ShapeStretch));
            ShapeAngle.Labeled(nameof(ShapeAngle));
            ShapeSize.Labeled(nameof(ShapeSize));
            Edge.Labeled(nameof(Edge));
            EdgeGlow.Labeled(nameof(EdgeGlow));
            SizeResponse.Labeled(nameof(SizeResponse));
            Flatten.Labeled(nameof(Flatten));
            Jitter.Labeled(nameof(Jitter));
            Repeat.Labeled(nameof(Repeat));
            Mirror.Labeled(nameof(Mirror));
        }

        public ModulatableVector2 CellSize { get; }
        public ModulatableValue<float> Stagger => Bindables[2];
        public ModulatableValue<float> GridAngle => Bindables[3];
        public ModulatableValue<float> Sides => Bindables[4];
        public ModulatableValue<float> Roundness => Bindables[5];
        public ModulatableValue<float> Star => Bindables[6];
        public ModulatableValue<float> ShapeStretch => Bindables[7];
        public ModulatableValue<float> ShapeAngle => Bindables[8];
        public ModulatableValue<float> ShapeSize => Bindables[9];
        public ModulatableValue<float> Edge => Bindables[10];
        public ModulatableValue<float> EdgeGlow => Bindables[11];
        public GenericValue<Read> SizeBy { get; set; }
        public ModulatableValue<float> SizeResponse => Bindables[12];
        public GenericValue<string> Background { get; set; }
        public ModulatableValue<float> Flatten => Bindables[13];
        public ModulatableValue<float> Jitter => Bindables[14];
        public ModulatableValue<float> Repeat => Bindables[15];
        public ModulatableValue<float> Mirror => Bindables[16];

        [ObservableProperty]
        private bool shapeIsExpanded;

        [ObservableProperty]
        private bool pictureIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new MosaicModel
            {
                CellSize = (ModulatableVector2Model)CellSize.ToModel(),
                Stagger = (ModulatableValueModel<float>)Stagger.ToModel(),
                GridAngle = (ModulatableValueModel<float>)GridAngle.ToModel(),
                Sides = (ModulatableValueModel<float>)Sides.ToModel(),
                Roundness = (ModulatableValueModel<float>)Roundness.ToModel(),
                Star = (ModulatableValueModel<float>)Star.ToModel(),
                ShapeStretch = (ModulatableValueModel<float>)ShapeStretch.ToModel(),
                ShapeAngle = (ModulatableValueModel<float>)ShapeAngle.ToModel(),
                ShapeSize = (ModulatableValueModel<float>)ShapeSize.ToModel(),
                Edge = (ModulatableValueModel<float>)Edge.ToModel(),
                EdgeGlow = (ModulatableValueModel<float>)EdgeGlow.ToModel(),
                SizeBy = (GenericValueModel<Read>)SizeBy.ToModel(),
                SizeResponse = (ModulatableValueModel<float>)SizeResponse.ToModel(),
                Background = (GenericValueModel<string>)Background.ToModel(),
                Flatten = (ModulatableValueModel<float>)Flatten.ToModel(),
                Jitter = (ModulatableValueModel<float>)Jitter.ToModel(),
                Repeat = (ModulatableValueModel<float>)Repeat.ToModel(),
                Mirror = (ModulatableValueModel<float>)Mirror.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (MosaicModel)model;
            LoadBaseModel(m);
            CellSize.FromModel(m.CellSize);
            Stagger.FromModel(m.Stagger);
            GridAngle.FromModel(m.GridAngle);
            Sides.FromModel(m.Sides);
            Roundness.FromModel(m.Roundness);
            Star.FromModel(m.Star);
            ShapeStretch.FromModel(m.ShapeStretch);
            ShapeAngle.FromModel(m.ShapeAngle);
            ShapeSize.FromModel(m.ShapeSize);
            Edge.FromModel(m.Edge);
            EdgeGlow.FromModel(m.EdgeGlow);
            SizeBy.FromModel(m.SizeBy);
            SizeResponse.FromModel(m.SizeResponse);
            Background.FromModel(m.Background);
            Flatten.FromModel(m.Flatten);
            Jitter.FromModel(m.Jitter);
            Repeat.FromModel(m.Repeat);
            Mirror.FromModel(m.Mirror);
        }
    }
}
