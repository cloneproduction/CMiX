// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Convolution.
    public static class ConvolutionPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("Convolution", new ConvolutionModel()),
            Factory("HighPass", new ConvolutionModel
            {
                Row0 = Row(-0.5f, -0.5f, -0.5f), Row1 = Row(-0.5f, 4f, -0.5f), Row2 = Row(-0.5f, -0.5f, -0.5f),
                Bias = Of("Bias", 0.5f), Blend = BlendOf(BlendMode.Overlay),
            }),
            Factory("Sharpen3x3", new ConvolutionModel
            {
                Row0 = Row(0f, -1f, 0f), Row1 = Row(-1f, 5f, -1f), Row2 = Row(0f, -1f, 0f),
            }),
            Factory("Emboss", new ConvolutionModel
            {
                Row0 = Row(-2f, -1f, 0f), Row1 = Row(-1f, 0f, 1f), Row2 = Row(0f, 1f, 2f), Bias = Of("Bias", 0.5f),
            }),
        };

        private static ModulatableVector3Model Row(float x, float y, float z) => ModulatableVector3Model.Of(x, y, z);

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        private static BlendModel BlendOf(BlendMode mode) => new()
        {
            IsEnabled = new GenericValueModel<bool>(true),
            BlendMode = new GenericValueModel<BlendMode>(mode),
        };

        private static Preset Factory(string name, ConvolutionModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
