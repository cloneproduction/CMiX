// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Compositing;

public abstract record ComposableModelBase : ItemModel
{
    public CompositingSettingsModel Compositing { get; init; } = new();
    public MaskSettingsModel Mask { get; init; } = new();
    public PrefabManagerModel TextureModifierManager { get; init; } = new();
    public PrefabManagerModel ModifierManager { get; init; } = new();
    public GenericValueModel<int> SelectedOutput { get; init; } = new(0);
    public TextureResolutionModel TextureResolution { get; init; } = new();
}
