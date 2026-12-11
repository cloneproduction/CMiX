// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs.Managers;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Stylize)]
    public partial class Kaleidoscope : TextureFilterBase
    {
        public Kaleidoscope(PartFactory parts) : base(parts)
        {
            MapSelector = parts.Make<PrefabManager>();
            MapSpace = parts.Value<TextureSpace>().Labeled(nameof(MapSpace));
            MapFactors = parts.Make<ModulatableVector4>().Labeled(nameof(MapFactors));
            Center = parts.Make<ModulatableVector2>().Labeled(nameof(Center));
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
            Count = parts.Modulatable<float>().Labeled(nameof(Count));
            Rotation = parts.Modulatable<float>().Labeled(nameof(Rotation));
            Zoom = parts.Modulatable<float>().Labeled(nameof(Zoom));
            Iterations = parts.Modulatable<float>().Labeled(nameof(Iterations));
            IterationZoom = parts.Modulatable<float>().Labeled(nameof(IterationZoom));
            FoldRadius = parts.Modulatable<float>().Labeled(nameof(FoldRadius));
            CellRotation = parts.Modulatable<float>().Labeled(nameof(CellRotation));
            CellOffset = parts.Make<ModulatableVector2>().Labeled(nameof(CellOffset));
            CellScale = parts.Make<ModulatableVector2>().Labeled(nameof(CellScale));

            // The order of the shader pins.
            Bindables = new()
            {
                Center.X, Center.Y,
                Amount, Count, Rotation, Zoom, Iterations, IterationZoom, FoldRadius, CellRotation,
                CellOffset.X, CellOffset.Y,
                CellScale.X, CellScale.Y,
                MapFactors.X, MapFactors.Y, MapFactors.Z, MapFactors.W
            };

            RefuseLoops();
        }

        // The map, Input 2 of the node. An empty selector changes nothing.
        public PrefabManager MapSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { MapSelector };

        public GenericValue<TextureSpace> MapSpace { get; set; }
        public ModulatableVector4 MapFactors { get; }
        public ModulatableVector2 Center { get; }
        public ModulatableValue<float> Amount { get; }
        public ModulatableValue<float> Count { get; }
        public ModulatableValue<float> Rotation { get; }
        public ModulatableValue<float> Zoom { get; }
        public ModulatableValue<float> Iterations { get; }
        public ModulatableValue<float> IterationZoom { get; }
        public ModulatableValue<float> FoldRadius { get; }
        public ModulatableValue<float> CellRotation { get; }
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
