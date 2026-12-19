// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Texturing;

// The members that every shader model holds, with their defaults. The JSON keys are fixed.
public abstract record TextureShaderModel : ItemModel
{
    public Transform2DModel Transform2D { get; set; } = new();
    // The name of the preset that the shader was applied from. Null when there is none.
    public GenericValueModel<string> PresetName { get; set; } = new();
    public PrefabManagerModel ModulatorManager { get; set; } = new();
}
