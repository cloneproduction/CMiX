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
            SizeBy.Labeled(nameof(SizeBy));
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
    }
}
