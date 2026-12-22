// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Assets;
using CMiX.Core.Compositing;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation.BaseControls;
using CMiX.Hap.Playback;

namespace CMiX.Core.Texturing.Sources;

public record VideoPlayerModel : ItemModel
{
    public ModulatableValueModel<bool> DoSeek { get; set; } = ModulatableValueModel<bool>.Of(false);
    public ModulatableValueModel<float> SeekTarget { get; set; } = ModulatableValueModel<float>.Of(0);
    public ModulatableValueModel<bool> Playing { get; set; } = ModulatableValueModel<bool>.Of(true);
    public ModulatableValueModel<float> Speed { get; set; } = ModulatableValueModel<float>.Of(1);
    public ModulatableValueModel<float> Volume { get; set; } = ModulatableValueModel<float>.Of(1);
    public GenericValueModel<PlayMode> PlayMode { get; set; } = new(Hap.Playback.PlayMode.Loop);
    public GenericValueModel<PlayDirection> Direction { get; set; } = new(PlayDirection.Forward);
    public GenericValueModel<float> FPS { get; set; } = new(60f);
    public AssetSelectorModel AssetSelector { get; set; } = new();
    public CompositingSettingsModel Compositing { get; set; } = new();
    public MaskSettingsModel Mask { get; set; } = new();
    public PrefabManagerModel TextureModifierManager { get; set; } = new();
    public PrefabManagerModel ModifierManager { get; set; } = new();
    public GenericValueModel<int> SelectedOutput { get; set; } = new(0);
    public PrefabManagerModel ModulatorManager { get; set; } = new();
}
