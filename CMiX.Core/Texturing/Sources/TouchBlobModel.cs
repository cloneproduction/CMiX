// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Texturing.Sources;

public record TouchBlobModel : ItemModel
{
    public TextureResolutionModel TextureResolution { get; set; } = new() { Resolution = new(1024, 1024) };
    public GenericValueModel<float> Size { get; set; } = new(0.2f);
    public CompositingSettingsModel Compositing { get; set; } = new();
    public MaskSettingsModel Mask { get; set; } = new();
    public PrefabManagerModel TextureModifierManager { get; set; } = new();
    public PrefabManagerModel ModifierManager { get; set; } = new();
    public GenericValueModel<int> SelectedOutput { get; set; } = new(0);
    public PrefabManagerModel ModulatorManager { get; set; } = new();
    public GenericValueModel<string> Color { get; set; } = new("#FFFFFF");
    public GenericValueModel<string> Background { get; set; } = new("#000000");
}
