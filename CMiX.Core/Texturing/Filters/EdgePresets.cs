// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Edge.
    public static class EdgePresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Edge Sobel", new EdgeModel()),
            Preset.Named("Motor Saw", new EdgeModel
            {
                Method = new(EdgeMethod.MotorSaw), Gain = Of("Gain", 4f), Threshold = Of("Threshold", 0.5f),
            }),
            Preset.Named("Aie Kick", new EdgeModel
            {
                Method = new(EdgeMethod.AieKick), Gain = Of("Gain", 4f), Threshold = Of("Threshold", 0.5f),
            }),
            Preset.Named("Edge Charcoal", new EdgeModel
            {
                Method = new(EdgeMethod.CharcoalTinted), Gain = Of("Gain", 4f), Threshold = Of("Threshold", 0.5f),
            }),
            Preset.Named("Charcoal", new EdgeModel
            {
                Method = new(EdgeMethod.Charcoal), Gain = Of("Gain", 1f), Threshold = Of("Threshold", 0.2f),
            }),
        };

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);
    }
}
