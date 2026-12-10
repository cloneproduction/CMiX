// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Transformation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Stylize)]
    public partial class Mosaic : TextureFilterBase
    {
        public Mosaic(PartFactory parts) : base(parts)
        {
            CellSize = parts.Make<ModulatableVector2>().Labeled(nameof(CellSize));
            Stagger = parts.Modulatable<float>().Labeled(nameof(Stagger));
            GridAngle = parts.Modulatable<float>().Labeled(nameof(GridAngle));
            Sides = parts.Modulatable<float>().Labeled(nameof(Sides));
            Roundness = parts.Modulatable<float>().Labeled(nameof(Roundness));
            Star = parts.Modulatable<float>().Labeled(nameof(Star));
            ShapeStretch = parts.Modulatable<float>().Labeled(nameof(ShapeStretch));
            ShapeAngle = parts.Modulatable<float>().Labeled(nameof(ShapeAngle));
            ShapeSize = parts.Modulatable<float>().Labeled(nameof(ShapeSize));
            Edge = parts.Modulatable<float>().Labeled(nameof(Edge));
            EdgeGlow = parts.Modulatable<float>().Labeled(nameof(EdgeGlow));
            SizeBy = parts.Value<Read>().Labeled(nameof(SizeBy));
            SizeResponse = parts.Modulatable<float>().Labeled(nameof(SizeResponse));
            Background = parts.Value<string>().Labeled(nameof(Background));
            Flatten = parts.Modulatable<float>().Labeled(nameof(Flatten));
            Jitter = parts.Modulatable<float>().Labeled(nameof(Jitter));
            Repeat = parts.Modulatable<float>().Labeled(nameof(Repeat));
            Mirror = parts.Modulatable<float>().Labeled(nameof(Mirror));

            // The order of the shader pins.
            Bindables = new()
            {
                CellSize.X, CellSize.Y, Stagger, GridAngle, Sides, Roundness, Star, ShapeStretch, ShapeAngle,
                ShapeSize, Edge, EdgeGlow, SizeResponse, Flatten, Jitter, Repeat, Mirror
            };
            Colors = new() { Background };
        }

        public ModulatableVector2 CellSize { get; }
        public ModulatableValue<float> Stagger { get; }
        public ModulatableValue<float> GridAngle { get; }
        public ModulatableValue<float> Sides { get; }
        public ModulatableValue<float> Roundness { get; }
        public ModulatableValue<float> Star { get; }
        public ModulatableValue<float> ShapeStretch { get; }
        public ModulatableValue<float> ShapeAngle { get; }
        public ModulatableValue<float> ShapeSize { get; }
        public ModulatableValue<float> Edge { get; }
        public ModulatableValue<float> EdgeGlow { get; }
        public GenericValue<Read> SizeBy { get; }
        public ModulatableValue<float> SizeResponse { get; }
        public GenericValue<string> Background { get; }
        public ModulatableValue<float> Flatten { get; }
        public ModulatableValue<float> Jitter { get; }
        public ModulatableValue<float> Repeat { get; }
        public ModulatableValue<float> Mirror { get; }

        [ObservableProperty]
        private bool shapeIsExpanded;

        [ObservableProperty]
        private bool pictureIsExpanded;
    }
}
