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
            Preset.Named("Threshold", new ThresholdModel()),
            Preset.Named("Pulse", new ThresholdModel
            {
                Read = ReadOf(Shaders.Read.Red), Low = Of("Low", 0.5f), High = Of("High", 1.5f), Softness = Of("Softness", 1f),
            }),
            Preset.Named("Pulse Amber", new ThresholdModel
            {
                Low = Of("Low", 0.4f), High = Of("High", 0.6f),
                Ramp = RampOf(new RampStop(0f, "#FF101830"), new RampStop(1f, "#FFFFB000")),
            }),
            Preset.Named("Shadows", new ThresholdModel
            {
                Low = Of("Low", -1f), High = Of("High", 0.33f), Softness = Of("Softness", 0.15f), Blend = BlendOf(BlendMode.Multiply),
            }),
            Preset.Named("Midtones", new ThresholdModel
            {
                Low = Of("Low", 0.33f), High = Of("High", 0.66f), Softness = Of("Softness", 0.15f), Blend = BlendOf(BlendMode.Multiply),
            }),
            Preset.Named("Highlights", new ThresholdModel
            {
                Low = Of("Low", 0.66f), High = Of("High", 2f), Softness = Of("Softness", 0.15f), Blend = BlendOf(BlendMode.Multiply),
            }),
            Preset.Named("Keying Luma", new ThresholdModel
            {
                Low = Of("Low", 0.42f), High = Of("High", 2f), Softness = Of("Softness", 0.16f),
            }),
            Preset.Named("Keying Channel", new ThresholdModel
            {
                Read = ReadOf(Shaders.Read.Alpha), Low = Of("Low", 0.4f), High = Of("High", 2f), Softness = Of("Softness", 0.2f),
                Ramp = RampOf(new RampStop(0f, "#00FFFFFF"), new RampStop(1f, "#FFFFFFFF")),
            }),
        };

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
