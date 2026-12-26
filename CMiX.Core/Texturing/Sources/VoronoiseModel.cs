// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Texturing.Sources;

public record VoronoiseModel : TextureSourceShaderModel
{
    public ModulatableValueModel<float> Time { get; set; } = ModulatableValueModel<float>.Of(0.0f);
    public ModulatableValueModel<float> Seed { get; set; } = ModulatableValueModel<float>.Of(0.0f);
    public ModulatableValueModel<float> Jitter { get; set; } = ModulatableValueModel<float>.Of(1.0f);
    public ModulatableValueModel<float> Blur { get; set; } = ModulatableValueModel<float>.Of(0.5f);
    public ModulatableValueModel<float> Contrast { get; set; } = ModulatableValueModel<float>.Of(1.0f);
    public ModulatableValueModel<float> Bias { get; set; } = ModulatableValueModel<float>.Of(0.0f);
    public GenericValueModel<string> ColorA { get; set; } = new("#FF000000");
    public GenericValueModel<string> ColorB { get; set; } = new("#FFFFFFFF");
}
