// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Wave.
    public static class WavePresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Wave Sine", new WaveModel()),
            Preset.Named("Wave Triangle", new WaveModel
            {
                Angle = Of("Angle", -0.25f), Sharpness = Of("Sharpness", -1f),
                Frequency = XOf(5.4f), Amplitude = XOf(0.0889f), Phase = XOf(-0.41f),
            }),
            Preset.Named("Wave Square", new WaveModel
            {
                Angle = Of("Angle", -0.25f), Sharpness = Of("Sharpness", 1f),
                Frequency = XOf(5.4f), Amplitude = XOf(0.0889f), Phase = XOf(-0.66f),
            }),
            Preset.Named("Wave Saw", new WaveModel
            {
                Angle = Of("Angle", -0.25f), Sharpness = Of("Sharpness", -1f), Skew = Of("Skew", 1f),
                Frequency = XOf(5.4f), Amplitude = XOf(0.0889f), Phase = XOf(-0.66f),
            }),
            Preset.Named("Wave Noise", new WaveModel
            {
                Angle = Of("Angle", -0.25f), Sharpness = Of("Sharpness", -1f), Frequency = XOf(0f),
                Noise = Of("Noise", 0.25f), NoiseScale = Of("Noise Scale", 20f), Amplitude = XOf(0.0889f),
                Phase = ModulatableVector2Model.Of(0f, 0f),
            }),
            Preset.Named("Distort Sin", new WaveModel
            {
                Angle = Of("Angle", -0.25f),
                Frequency = ModulatableVector2Model.Of(1.96f, 1.96f), Amplitude = ModulatableVector2Model.Of(0.04f, 0.04f),
                Phase = ModulatableVector2Model.Of(-0.06f, -0.06f),
                Octaves = ModulatableValueModel<int>.Of("Octaves", 1), OctaveScale = Of("Octave Scale", 0.5f),
            }),
        };

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        // A wave along Angle only: the cross wave keeps the amplitude 0.
        private static ModulatableVector2Model XOf(float x) => ModulatableVector2Model.Of(x, 0f);
    }
}
