// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Texturing.Filters;

[FilterCategory(FilterCategory.Color)]
public class Dither : TextureFilterBase
{
    public Dither(PartFactory parts) : base(parts)
    {
        Levels = parts.Modulatable<float>().Labeled(nameof(Levels));
        Bias = parts.Modulatable<float>().Labeled(nameof(Bias));
        Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
        Noise = parts.Modulatable<float>().Labeled(nameof(Noise));
        Offset = parts.Make<ModulatableVector2>().Labeled(nameof(Offset));
        Size = parts.Modulatable<float>().Labeled(nameof(Size));
        Softness = parts.Modulatable<float>().Labeled(nameof(Softness));

        // The order of the shader pins.
        Bindables = [Levels, Bias, Amount, Noise, Size, Softness, .. Offset.Bindables];
    }

    public ModulatableValue<float> Levels { get; }
    public ModulatableValue<float> Bias { get; }
    public ModulatableValue<float> Amount { get; }
    public ModulatableValue<float> Noise { get; }
    public ModulatableValue<float> Softness { get; }
    public ModulatableVector2 Offset { get; }
    public ModulatableValue<float> Size { get; }
}
