// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using CMiX.Shaders;
using static CMiX.Core.Modulation.ModulatableValueModel<float>;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Convolution.
    public static class ConvolutionPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Sharpen3x3", new ConvolutionModel()),
            Preset.Named("Convolution", new ConvolutionModel { Kernel = new(ConvolutionKernel.Custom) }),
            Preset.Named("HighPass", new ConvolutionModel
            {
                Kernel = new(ConvolutionKernel.HighPass), Bias = Of(0.5f), Blend = BlendModel.Of(BlendMode.Overlay),
            }),
            Preset.Named("Emboss", new ConvolutionModel { Kernel = new(ConvolutionKernel.Emboss), Bias = Of(0.5f) }),
            Preset.Named("Soften", new ConvolutionModel { Kernel = new(ConvolutionKernel.Soften) }),
            Preset.Named("Edge", new ConvolutionModel { Kernel = new(ConvolutionKernel.Edge), Bias = Of(0.5f) }),
        };
    }
}
