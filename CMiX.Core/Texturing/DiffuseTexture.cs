// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Texturing;

public class DiffuseTexture : ControlBase, ITexture
{
    public DiffuseTexture(PartFactory parts)
    {
        TextureManager = parts.Make<PrefabManager>();
        Transform2D = parts.Make<Transform2D>();
        SamplerState = parts.Make<SamplerState>();
    }

    public PrefabManager TextureManager { get; set; }
    public Transform2D Transform2D { get; set; }
    public SamplerState SamplerState { get; set; }
}
