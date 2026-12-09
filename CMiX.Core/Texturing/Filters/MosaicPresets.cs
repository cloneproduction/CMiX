// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Mosaic, for a 1920 by 1080 composition.
    public static class MosaicPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Tiles", new MosaicModel()),
            Preset.Named("Mosaic", new MosaicModel
            {
                CellSize = ModulatableVector2Model.Of(120f, 120f),
                Flatten = Of("Flatten", 0f), Repeat = Of("Repeat", 16f),
            }),
            Preset.Named("Old Glass", new MosaicModel
            {
                CellSize = ModulatableVector2Model.Of(213.3f, 120f),
                Flatten = Of("Flatten", 0.5f),
            }),
            Preset.Named("Dots", new MosaicModel
            {
                CellSize = ModulatableVector2Model.Of(32f, 32f),
                Roundness = Of("Roundness", 1f), ShapeSize = Of("Shape Size", 0.96f),
                SizeBy = new GenericValueModel<Read>(Read.Max), SizeResponse = Of("Size Response", 1f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Preset.Named("Halftone 0", new MosaicModel
            {
                CellSize = ModulatableVector2Model.Of(18f, 18f),
                Roundness = Of("Roundness", 1f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Preset.Named("Halftone 1", new MosaicModel
            {
                CellSize = ModulatableVector2Model.Of(18f, 18f),
                Roundness = Of("Roundness", 1f), ShapeSize = Of("Shape Size", 1.155f),
                SizeBy = new GenericValueModel<Read>(Read.Length), SizeResponse = Of("Size Response", 1f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Preset.Named("Halftone 2", new MosaicModel
            {
                CellSize = ModulatableVector2Model.Of(18f, 18f),
                Roundness = Of("Roundness", 1f), ShapeSize = Of("Shape Size", 1.155f),
                SizeBy = new GenericValueModel<Read>(Read.Length), SizeResponse = Of("Size Response", 1f),
                Edge = Of("Edge", 0f), EdgeGlow = Of("Edge Glow", 1.35f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Preset.Named("Halftone 3", new MosaicModel
            {
                CellSize = ModulatableVector2Model.Of(18f, 18f),
                Roundness = Of("Roundness", 1f), ShapeSize = Of("Shape Size", 2f),
                SizeBy = new GenericValueModel<Read>(Read.Red), SizeResponse = Of("Size Response", 1f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Preset.Named("Halftone 4", new MosaicModel
            {
                CellSize = ModulatableVector2Model.Of(18f, 18f),
                ShapeStretch = Of("Shape Stretch", 1f), ShapeAngle = Of("Shape Angle", 0.25f),
                ShapeSize = Of("Shape Size", 0.577f),
                SizeBy = new GenericValueModel<Read>(Read.Length), SizeResponse = Of("Size Response", 1f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Preset.Named("Luma Dots", new MosaicModel
            {
                CellSize = ModulatableVector2Model.Of(8f, 8f),
                Roundness = Of("Roundness", 1f), ShapeSize = Of("Shape Size", 1.2f),
                SizeBy = new GenericValueModel<Read>(Read.Luma), SizeResponse = Of("Size Response", 1f),
                Background = new GenericValueModel<string>("#FFFFFFFF"),
            }),
            Preset.Named("Thermal Printer", new MosaicModel
            {
                CellSize = ModulatableVector2Model.Of(8f, 8f),
                ShapeStretch = Of("Shape Stretch", 1f), ShapeAngle = Of("Shape Angle", 0.25f),
                SizeBy = new GenericValueModel<Read>(Read.Luma), SizeResponse = Of("Size Response", 1f),
                Edge = Of("Edge", 0f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Preset.Named("Cross Stitch", new MosaicModel
            {
                CellSize = ModulatableVector2Model.Of(10f, 10f),
                Star = Of("Star", 0.85f), ShapeSize = Of("Shape Size", 0.95f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Preset.Named("Crochet", new MosaicModel
            {
                CellSize = ModulatableVector2Model.Of(8f, 8f),
                Roundness = Of("Roundness", 1f), ShapeStretch = Of("Shape Stretch", 0.16f),
                ShapeAngle = Of("Shape Angle", 0.18f), Mirror = Of("Mirror", 1f), Edge = Of("Edge", 2f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Preset.Named("Hexagonize", new MosaicModel
            {
                CellSize = ModulatableVector2Model.Of(32f, 27.7f),
                Stagger = Of("Stagger", 0.5f), Sides = Of("Sides", 6f),
            }),
            Preset.Named("Hatch Line", new MosaicModel
            {
                CellSize = ModulatableVector2Model.Of(4f, 4f),
                GridAngle = Of("Grid Angle", 0.36f), ShapeAngle = Of("Shape Angle", 0.36f),
                ShapeStretch = Of("Shape Stretch", 1f), ShapeSize = Of("Shape Size", 1.25f),
                SizeBy = new GenericValueModel<Read>(Read.Max), SizeResponse = Of("Size Response", -1f),
                Flatten = Of("Flatten", 0f),
                Background = new GenericValueModel<string>("#FFFFFFFF"),
            }),
            Preset.Named("Hatch Dot", new MosaicModel
            {
                CellSize = ModulatableVector2Model.Of(12f, 12f),
                Roundness = Of("Roundness", 1f),
                SizeBy = new GenericValueModel<Read>(Read.Max), SizeResponse = Of("Size Response", -1f),
                Flatten = Of("Flatten", 0f),
                Background = new GenericValueModel<string>("#FFFFFFFF"),
            }),
            Preset.Named("Hatch Square", new MosaicModel
            {
                CellSize = ModulatableVector2Model.Of(8f, 8f),
                GridAngle = Of("Grid Angle", 0.08f), ShapeAngle = Of("Shape Angle", 0.08f),
                SizeBy = new GenericValueModel<Read>(Read.Luma), SizeResponse = Of("Size Response", 1f),
                Flatten = Of("Flatten", 0f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Preset.Named("Hatch Cross", new MosaicModel
            {
                CellSize = ModulatableVector2Model.Of(12f, 12f),
                GridAngle = Of("Grid Angle", 0.125f), ShapeAngle = Of("Shape Angle", 0.125f),
                SizeBy = new GenericValueModel<Read>(Read.Luma), SizeResponse = Of("Size Response", 1f),
                Flatten = Of("Flatten", 0f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
        };

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);
    }
}
