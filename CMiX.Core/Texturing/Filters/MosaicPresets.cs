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
            Factory("Tiles", new MosaicModel()),
            Factory("Mosaic", new MosaicModel
            {
                CellWidth = Of("Cell Width", 120f), CellHeight = Of("Cell Height", 120f),
                Flatten = Of("Flatten", 0f), Repeat = Of("Repeat", 16f),
            }),
            Factory("Old Glass", new MosaicModel
            {
                CellWidth = Of("Cell Width", 213.3f), CellHeight = Of("Cell Height", 120f),
                Flatten = Of("Flatten", 0.5f),
            }),
            Factory("Dots", new MosaicModel
            {
                CellWidth = Of("Cell Width", 32f), CellHeight = Of("Cell Height", 32f),
                Roundness = Of("Roundness", 1f), ShapeSize = Of("Shape Size", 0.96f),
                SizeBy = new GenericValueModel<Read>(Read.Max), SizeResponse = Of("Size Response", 1f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Factory("Halftone 0", new MosaicModel
            {
                CellWidth = Of("Cell Width", 18f), CellHeight = Of("Cell Height", 18f),
                Roundness = Of("Roundness", 1f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Factory("Halftone 1", new MosaicModel
            {
                CellWidth = Of("Cell Width", 18f), CellHeight = Of("Cell Height", 18f),
                Roundness = Of("Roundness", 1f), ShapeSize = Of("Shape Size", 1.155f),
                SizeBy = new GenericValueModel<Read>(Read.Length), SizeResponse = Of("Size Response", 1f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Factory("Halftone 2", new MosaicModel
            {
                CellWidth = Of("Cell Width", 18f), CellHeight = Of("Cell Height", 18f),
                Roundness = Of("Roundness", 1f), ShapeSize = Of("Shape Size", 1.155f),
                SizeBy = new GenericValueModel<Read>(Read.Length), SizeResponse = Of("Size Response", 1f),
                Edge = Of("Edge", 0f), EdgeGlow = Of("Edge Glow", 1.35f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Factory("Halftone 3", new MosaicModel
            {
                CellWidth = Of("Cell Width", 18f), CellHeight = Of("Cell Height", 18f),
                Roundness = Of("Roundness", 1f), ShapeSize = Of("Shape Size", 2f),
                SizeBy = new GenericValueModel<Read>(Read.Red), SizeResponse = Of("Size Response", 1f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Factory("Halftone 4", new MosaicModel
            {
                CellWidth = Of("Cell Width", 18f), CellHeight = Of("Cell Height", 18f),
                ShapeStretch = Of("Shape Stretch", 1f), ShapeAngle = Of("Shape Angle", 0.25f),
                ShapeSize = Of("Shape Size", 0.577f),
                SizeBy = new GenericValueModel<Read>(Read.Length), SizeResponse = Of("Size Response", 1f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Factory("Luma Dots", new MosaicModel
            {
                CellWidth = Of("Cell Width", 8f), CellHeight = Of("Cell Height", 8f),
                Roundness = Of("Roundness", 1f), ShapeSize = Of("Shape Size", 1.2f),
                SizeBy = new GenericValueModel<Read>(Read.Luma), SizeResponse = Of("Size Response", 1f),
                Background = new GenericValueModel<string>("#FFFFFFFF"),
            }),
            Factory("Thermal Printer", new MosaicModel
            {
                CellWidth = Of("Cell Width", 8f), CellHeight = Of("Cell Height", 8f),
                ShapeStretch = Of("Shape Stretch", 1f), ShapeAngle = Of("Shape Angle", 0.25f),
                SizeBy = new GenericValueModel<Read>(Read.Luma), SizeResponse = Of("Size Response", 1f),
                Edge = Of("Edge", 0f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Factory("Cross Stitch", new MosaicModel
            {
                CellWidth = Of("Cell Width", 10f), CellHeight = Of("Cell Height", 10f),
                Star = Of("Star", 0.85f), ShapeSize = Of("Shape Size", 0.95f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Factory("Crochet", new MosaicModel
            {
                CellWidth = Of("Cell Width", 8f), CellHeight = Of("Cell Height", 8f),
                Roundness = Of("Roundness", 1f), ShapeStretch = Of("Shape Stretch", 0.16f),
                ShapeAngle = Of("Shape Angle", 0.18f), Mirror = Of("Mirror", 1f), Edge = Of("Edge", 2f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Factory("Hexagonize", new MosaicModel
            {
                CellWidth = Of("Cell Width", 32f), CellHeight = Of("Cell Height", 27.7f),
                Stagger = Of("Stagger", 0.5f), Sides = Of("Sides", 6f),
            }),
            Factory("Hatch Line", new MosaicModel
            {
                CellWidth = Of("Cell Width", 4f), CellHeight = Of("Cell Height", 4f),
                GridAngle = Of("Grid Angle", 0.36f), ShapeAngle = Of("Shape Angle", 0.36f),
                ShapeStretch = Of("Shape Stretch", 1f), ShapeSize = Of("Shape Size", 1.25f),
                SizeBy = new GenericValueModel<Read>(Read.Max), SizeResponse = Of("Size Response", -1f),
                Flatten = Of("Flatten", 0f),
                Background = new GenericValueModel<string>("#FFFFFFFF"),
            }),
            Factory("Hatch Dot", new MosaicModel
            {
                CellWidth = Of("Cell Width", 12f), CellHeight = Of("Cell Height", 12f),
                Roundness = Of("Roundness", 1f),
                SizeBy = new GenericValueModel<Read>(Read.Max), SizeResponse = Of("Size Response", -1f),
                Flatten = Of("Flatten", 0f),
                Background = new GenericValueModel<string>("#FFFFFFFF"),
            }),
            Factory("Hatch Square", new MosaicModel
            {
                CellWidth = Of("Cell Width", 8f), CellHeight = Of("Cell Height", 8f),
                GridAngle = Of("Grid Angle", 0.08f), ShapeAngle = Of("Shape Angle", 0.08f),
                SizeBy = new GenericValueModel<Read>(Read.Luma), SizeResponse = Of("Size Response", 1f),
                Flatten = Of("Flatten", 0f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
            Factory("Hatch Cross", new MosaicModel
            {
                CellWidth = Of("Cell Width", 12f), CellHeight = Of("Cell Height", 12f),
                GridAngle = Of("Grid Angle", 0.125f), ShapeAngle = Of("Shape Angle", 0.125f),
                SizeBy = new GenericValueModel<Read>(Read.Luma), SizeResponse = Of("Size Response", 1f),
                Flatten = Of("Flatten", 0f),
                Background = new GenericValueModel<string>("#FF000000"),
            }),
        };

        private static Preset Factory(string name, MosaicModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);
    }
}
