// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Text;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Texturing.Sources;

public record TypeWriterModel : ItemModel
{
    public GenericValueModel<string> StringControl { get; set; } = new("CMiX");
    public GenericValueModel<string> FontColor { get; set; } = new("#ff000000");
    public GenericValueModel<string> BackgroundColor { get; set; } = new("#00000000");
    public TextureResolutionModel TextureResolution { get; set; } = new() { Resolution = new(1024, 1024) };
    public Vector2Model Position { get; set; } = new();
    public GenericValueModel<float> FontSize { get; set; } = new(0.45f);
    public GenericValueModel<string> FontFamily { get; set; } = new("Arial");
    public GenericValueModel<TextStyle> Style { get; set; } = new(TextStyle.Normal);
    public CompositingSettingsModel Compositing { get; set; } = new();
    public MaskSettingsModel Mask { get; set; } = new();
    public PrefabManagerModel TextureModifierManager { get; set; } = new();
    public PrefabManagerModel ModifierManager { get; set; } = new();
    public GenericValueModel<int> SelectedOutput { get; set; } = new(0);
    public PrefabManagerModel ModulatorManager { get; set; } = new();
}
