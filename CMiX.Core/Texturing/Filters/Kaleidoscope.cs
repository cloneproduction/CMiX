// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Stylize)]
    public partial class Kaleidoscope : TextureFilterBase
    {
        public Kaleidoscope(PrefabService prefabService,
                            PrefabManager mapSelector,
                            GenericValue<TextureSpace> mapSpace,
                            ModulatableVector4 mapFactors,
                            ModulatableVector2 center,
                            ModulatableValue<float> amount,
                            ModulatableValue<float> count,
                            ModulatableValue<float> rotation,
                            ModulatableValue<float> zoom,
                            ModulatableValue<float> iterations,
                            ModulatableValue<float> iterationZoom,
                            ModulatableValue<float> foldRadius,
                            ModulatableValue<float> cellRotation,
                            ModulatableVector2 cellOffset,
                            ModulatableVector2 cellScale,
                            Blend blend,
                            Transform2D transform2D,
                            GenericValue<SampleMode> sampleMode,
                            SamplerState samplerState,
                            ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            MapSelector = mapSelector;
            MapSpace = mapSpace;
            MapFactors = mapFactors;
            Center = center;
            CellOffset = cellOffset;
            CellScale = cellScale;

            Bindables = new List<ModulatableValue<float>>
            {
                center.X, center.Y,
                amount, count, rotation, zoom, iterations, iterationZoom, foldRadius, cellRotation,
                cellOffset.X, cellOffset.Y,
                cellScale.X, cellScale.Y,
                mapFactors.X, mapFactors.Y, mapFactors.Z, mapFactors.W
            };
            MapSpace.Labeled(nameof(MapSpace));
            RefuseLoops();
            MapFactors.Labeled(nameof(MapFactors));
            Center.Labeled(nameof(Center));
            Amount.Labeled(nameof(Amount));
            Count.Labeled(nameof(Count));
            Rotation.Labeled(nameof(Rotation));
            Zoom.Labeled(nameof(Zoom));
            Iterations.Labeled(nameof(Iterations));
            IterationZoom.Labeled(nameof(IterationZoom));
            FoldRadius.Labeled(nameof(FoldRadius));
            CellRotation.Labeled(nameof(CellRotation));
            CellOffset.Labeled(nameof(CellOffset));
            CellScale.Labeled(nameof(CellScale));
        }

        // The map, Input 2 of the node. An empty selector changes nothing.
        public PrefabManager MapSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { MapSelector };

        public GenericValue<TextureSpace> MapSpace { get; set; }
        public ModulatableVector4 MapFactors { get; }
        public ModulatableVector2 Center { get; }
        public ModulatableValue<float> Amount => Bindables[2];
        public ModulatableValue<float> Count => Bindables[3];
        public ModulatableValue<float> Rotation => Bindables[4];
        public ModulatableValue<float> Zoom => Bindables[5];
        public ModulatableValue<float> Iterations => Bindables[6];
        public ModulatableValue<float> IterationZoom => Bindables[7];
        public ModulatableValue<float> FoldRadius => Bindables[8];
        public ModulatableValue<float> CellRotation => Bindables[9];
        public ModulatableVector2 CellOffset { get; }
        public ModulatableVector2 CellScale { get; }

        [ObservableProperty]
        private bool foldsIsExpanded;

        [ObservableProperty]
        private bool cellIsExpanded;

        [ObservableProperty]
        private bool mapIsExpanded;
    }
}
