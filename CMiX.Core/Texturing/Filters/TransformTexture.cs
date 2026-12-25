// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Texturing.Filters;

[FilterCategory(FilterCategory.Distortion)]
public class TransformTexture : TextureFilterBase
{
    public TransformTexture(PartFactory parts) : base(parts)
    {
        Translate = parts.Make<ModulatableVector2>().Labeled(nameof(Translate));
        Scale = parts.Make<ModulatableVector2>().Labeled(nameof(Scale));
        Rotation = parts.Modulatable<float>().Labeled(nameof(Rotation));
        Uniform = parts.Modulatable<float>().Labeled(nameof(Uniform));

        // The order of the shader pins.
        Bindables =
        [
            Rotation, Uniform,
            .. Translate.Bindables,
            .. Scale.Bindables
        ];
    }

    public ModulatableVector2 Translate { get; }
    public ModulatableVector2 Scale { get; }
    public ModulatableValue<float> Rotation { get; }
    public ModulatableValue<float> Uniform { get; }
}
