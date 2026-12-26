// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Transformation;

public class TransformSRT : ControlBase
{
    public TransformSRT(PartFactory parts)
    {
        UniformScale = parts.Value<float>();
        Scale = parts.Make<Vector3>();
        Position =parts.Make<Vector3>();
        Rotation = parts.Make<Vector3>();
    }

    public GenericValue<float> UniformScale { get; set; }
    public Vector3 Scale { get; set; }
    public Vector3 Position{ get; set; }
    public Vector3 Rotation { get; set; }
}
