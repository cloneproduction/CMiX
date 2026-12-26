// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation.Modifiers;

// The Offset, Scale, Rotation and UniformScale values of TexCoordModifier. The owner saves and loads them.
public class TexCoordTransform
{
    public TexCoordTransform(PartFactory parts)
    {
        Offset = parts.Make<ModulatableVector2>().Labeled(nameof(Offset));
        Scale = parts.Make<ModulatableVector2>().Labeled(nameof(Scale));
        Rotation = parts.Modulatable<float>().Labeled(nameof(Rotation));
        UniformScale = parts.Modulatable<float>().Labeled(nameof(UniformScale));
    }

    public ModulatableVector2 Offset { get; }
    public ModulatableVector2 Scale { get; }
    public ModulatableValue<float> Rotation { get; }
    public ModulatableValue<float> UniformScale { get; }

    public List<ModulatableValue<float>> Bindables =>
        [.. Offset.Bindables, .. Scale.Bindables, Rotation, UniformScale];
}
