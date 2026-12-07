// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Colors;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Threshold.
    public static class ThresholdPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("Threshold", new ThresholdModel()),
            Factory("Pulse", new ThresholdModel
            {
                Read = ReadOf(Shaders.Read.Red), Low = Of("Low", 0.5f), High = Of("High", 1.5f), Softness = Of("Softness", 1f),
            }),
            Factory("Pulse Amber", new ThresholdModel
            {
                Low = Of("Low", 0.4f), High = Of("High", 0.6f),
                Ramp = RampOf(new RampStop(0f, "#FF101830"), new RampStop(1f, "#FFFFB000")),
            }),
            Factory("Shadows", new ThresholdModel
            {
                Low = Of("Low", -1f), High = Of("High", 0.33f), Softness = Of("Softness", 0.15f), Blend = BlendOf(BlendMode.Multiply),
            }),
            Factory("Midtones", new ThresholdModel
            {
                Low = Of("Low", 0.33f), High = Of("High", 0.66f), Softness = Of("Softness", 0.15f), Blend = BlendOf(BlendMode.Multiply),
            }),
            Factory("Highlights", new ThresholdModel
            {
                Low = Of("Low", 0.66f), High = Of("High", 2f), Softness = Of("Softness", 0.15f), Blend = BlendOf(BlendMode.Multiply),
            }),
            Factory("Keying Luma", new ThresholdModel
            {
                Low = Of("Low", 0.42f), High = Of("High", 2f), Softness = Of("Softness", 0.16f),
            }),
            Factory("Keying Channel", new ThresholdModel
            {
                Read = ReadOf(Shaders.Read.Alpha), Low = Of("Low", 0.4f), High = Of("High", 2f), Softness = Of("Softness", 0.2f),
                Ramp = RampOf(new RampStop(0f, "#00FFFFFF"), new RampStop(1f, "#FFFFFFFF")),
            }),
        };

        private static Preset Factory(string name, ThresholdModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        private static GenericValueModel<Read> ReadOf(Read value) => new(value);

        private static GenericValueModel<Ramp> RampOf(params RampStop[] stops) => new(new Ramp(stops));

        private static BlendModel BlendOf(BlendMode mode) => new()
        {
            IsEnabled = new GenericValueModel<bool>(true),
            BlendMode = new GenericValueModel<BlendMode>(mode),
        };
    }
}
