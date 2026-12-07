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
            Factory("Edge Sobel", new EdgeModel
            {
                Method = new(EdgeMethod.Sobel), Gain = Of("Gain", 4f), Threshold = Of("Threshold", 0.5f),
            }),
            Factory("Motor Saw", new EdgeModel
            {
                Method = new(EdgeMethod.MotorSaw), Gain = Of("Gain", 4f), Threshold = Of("Threshold", 0.5f),
            }),
            Factory("Aie Kick", new EdgeModel
            {
                Method = new(EdgeMethod.AieKick), Gain = Of("Gain", 4f), Threshold = Of("Threshold", 0.5f),
            }),
            Factory("Edge Charcoal", new EdgeModel
            {
                Method = new(EdgeMethod.CharcoalTinted), Gain = Of("Gain", 4f), Threshold = Of("Threshold", 0.5f),
            }),
            Factory("Charcoal", new EdgeModel
            {
                Method = new(EdgeMethod.Charcoal), Threshold = Of("Threshold", 0.2f),
            }),
        };

        private static Preset Factory(string name, EdgeModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);
    }
}
