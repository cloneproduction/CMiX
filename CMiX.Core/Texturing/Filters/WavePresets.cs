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
            Factory("Wave Sine", new WaveModel
            {
                Angle = Of("Angle", -0.25f), Frequency = XOf(0.8f),
                Amplitude = XOf(0.18f), Phase = XOf(-0.32f),
            }),
            Factory("Wave Triangle", new WaveModel
            {
                Angle = Of("Angle", -0.25f), Sharpness = Of("Sharpness", -1f),
                Frequency = XOf(5.4f), Amplitude = XOf(0.09f), Phase = XOf(-0.41f),
            }),
            Factory("Wave Square", new WaveModel
            {
                Sharpness = Of("Sharpness", 1f),
                Frequency = XOf(5.4f), Amplitude = XOf(0.09f), Phase = XOf(-0.66f),
            }),
            Factory("Wave Saw", new WaveModel
            {
                Sharpness = Of("Sharpness", -1f), Skew = Of("Skew", 1f),
                Frequency = XOf(5.4f), Amplitude = XOf(0.09f), Phase = XOf(-0.66f),
            }),
            Factory("Wave Noise", new WaveModel
            {
                Angle = Of("Angle", -0.25f), Sharpness = Of("Sharpness", -1f), Frequency = XOf(0f),
                Noise = Of("Noise", 0.25f), NoiseScale = Of("Noise Scale", 20f), Amplitude = XOf(0.09f),
            }),
            Factory("Distort Sin", new WaveModel
            {
                Angle = Of("Angle", -0.25f),
                Frequency = ModulatableVector2Model.Of(1.96f, 1.96f), Amplitude = ModulatableVector2Model.Of(0.04f, 0.04f),
                Phase = ModulatableVector2Model.Of(-0.98f, -0.98f),
                Octaves = new GenericValueModel<int>(3), OctaveScale = Of("Octave Scale", 0.5f),
            }),
        };

        private static Preset Factory(string name, WaveModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        // A wave along Angle only: the cross wave keeps the amplitude 0.
        private static ModulatableVector2Model XOf(float x) => ModulatableVector2Model.Of(x, 0f);
    }
}
