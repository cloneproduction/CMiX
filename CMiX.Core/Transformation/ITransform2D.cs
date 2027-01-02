// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;

namespace CMiX.Core.Transformation;

// The values that the Transform2D view shows.
public interface ITransform2D
{
    ModulatableValue<float> UniformScale { get; }
    ModulatableVector2 Offset { get; }
    ModulatableVector2 Scale { get; }
    ModulatableValue<float> Rotation { get; }
}
