// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Kaleidoscope.
    public static class KaleidoscopePresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("Kaleidoscope", new KaleidoscopeModel()),
            Factory("Mandala", new KaleidoscopeModel
            {
                Amount = Of("Amount", 1f), Count = Of("Count", 8f), Zoom = Of("Zoom", -1f), Iterations = Of("Iterations", 1f),
            }),
            Factory("Mirror", new KaleidoscopeModel
            {
                Amount = Of("Amount", 1f), Count = Of("Count", 1f), Zoom = Of("Zoom", 0f), Iterations = Of("Iterations", 1f),
            }),
            Factory("Folds", new KaleidoscopeModel
            {
                Amount = Of("Amount", 1f), Count = Of("Count", 4f), Zoom = Of("Zoom", 0f), Iterations = Of("Iterations", 4f),
                IterationZoom = Of("Iteration Zoom", 0.5f), FoldRadius = Of("Fold Radius", 0.3f),
            }),
            Factory("Spin", new KaleidoscopeModel
            {
                Amount = Of("Amount", 1f), Count = Of("Count", 6f), Zoom = Of("Zoom", -1f), Iterations = Of("Iterations", 1f),
                CellRotation = Of("Cell Rotation", 0.125f), CellScale = ModulatableVector2Model.Of(2f, 2f),
            }),
        };

        private static Preset Factory(string name, KaleidoscopeModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);
    }
}
