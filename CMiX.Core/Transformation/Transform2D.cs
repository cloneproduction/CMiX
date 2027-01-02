// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Transformation;

public class Transform2D : ControlBase, ITransform2D
{
    public Transform2D(PartFactory parts)
    {
        UniformScale = parts.Modulatable<float>().Labeled(nameof(UniformScale));
        Offset = parts.Make<ModulatableVector2>().Labeled(nameof(Offset));
        Scale = parts.Make<ModulatableVector2>().Labeled(nameof(Scale));
        Rotation = parts.Modulatable<float>().Labeled(nameof(Rotation));
    }

    public ModulatableValue<float> UniformScale { get; }
    public ModulatableVector2 Offset { get; }
    public ModulatableVector2 Scale { get; }
    public ModulatableValue<float> Rotation { get; }

    // The values that an owner with modulators adds to them.
    public IEnumerable<ModulatableValue<float>> Bindables =>
        [.. Offset.Bindables, .. Scale.Bindables, Rotation, UniformScale];
}
