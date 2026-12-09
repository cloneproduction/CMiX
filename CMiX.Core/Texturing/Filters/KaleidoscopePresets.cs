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
            Preset.Named("Kaleidoscope", new KaleidoscopeModel()),
            Preset.Named("Mandala", new KaleidoscopeModel
            {
                Amount = Of(1f), Count = Of(8f), Zoom = Of(-1f), Iterations = Of(1f),
            }),
            Preset.Named("Mirror", new KaleidoscopeModel
            {
                Amount = Of(1f), Count = Of(1f), Zoom = Of(0f), Iterations = Of(1f),
            }),
            Preset.Named("Folds", new KaleidoscopeModel
            {
                Amount = Of(1f), Count = Of(4f), Zoom = Of(0f), Iterations = Of(4f),
                IterationZoom = Of(0.5f), FoldRadius = Of(0.3f),
            }),
            Preset.Named("Spin", new KaleidoscopeModel
            {
                Amount = Of(1f), Count = Of(6f), Zoom = Of(-1f), Iterations = Of(1f),
                CellRotation = Of(0.125f), CellScale = ModulatableVector2Model.Of(2f, 2f),
            }),
        };

        private static ModulatableValueModel<float> Of(float value) =>
            ModulatableValueModel<float>.Of(value);
    }
}
