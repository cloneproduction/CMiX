// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Materials;

public class Material : ControlBase
{
    public Material(PartFactory parts)
    {
        MaterialSettings = parts.Make<MaterialSettings>();
    }

    public MaterialSettings MaterialSettings { get; set; }
}
