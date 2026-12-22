// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Texturing.Sources;

public record VideoInModel : ItemModel
{
    public CompositingSettingsModel Compositing { get; set; } = new();
    public MaskSettingsModel Mask { get; set; } = new();
    public PrefabManagerModel TextureModifierManager { get; set; } = new();
    public PrefabManagerModel ModifierManager { get; set; } = new();
    public GenericValueModel<int> SelectedOutput { get; set; } = new(0);
    public PrefabManagerModel ModulatorManager { get; set; } = new();
    public GenericValueModel<int> SizeX { get; set; } = new(1920);
    public GenericValueModel<int> SizeY { get; set; } = new(1080);
}
