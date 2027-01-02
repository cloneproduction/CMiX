// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Transformation;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Texturing.Filters;

[FilterCategory(FilterCategory.Distortion)]
public class TransformTexture : TextureFilterBase, ITransform2D
{
    public TransformTexture(PartFactory parts) : base(parts)
    {
        Offset = parts.Make<ModulatableVector2>().Labeled(nameof(Offset));
        Scale = parts.Make<ModulatableVector2>().Labeled(nameof(Scale));
        Rotation = parts.Modulatable<float>().Labeled(nameof(Rotation));
        UniformScale = parts.Modulatable<float>().Labeled(nameof(UniformScale));

        // The order of the shader pins.
        Bindables =
        [
            Rotation, UniformScale,
            .. Offset.Bindables,
            .. Scale.Bindables
        ];
    }

    public ModulatableVector2 Offset { get; }
    public ModulatableVector2 Scale { get; }
    public ModulatableValue<float> Rotation { get; }
    public ModulatableValue<float> UniformScale { get; }
}
