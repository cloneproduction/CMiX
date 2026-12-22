// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Texturing.Sources;

// The members that every shader source model holds. A source model with another default size sets it in its constructor.
public abstract record TextureSourceShaderModel : TextureShaderModel
{
    public CompositingSettingsModel Compositing { get; set; } = new();
    public MaskSettingsModel Mask { get; set; } = new();
    public PrefabManagerModel TextureModifierManager { get; set; } = new();
    public PrefabManagerModel ModifierManager { get; set; } = new();
    public GenericValueModel<int> SelectedOutput { get; set; } = new(0);
    public TextureResolutionModel TextureResolution { get; set; } = new();
}
