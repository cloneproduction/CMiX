// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Compositing;

public abstract partial class ComposableBase : Item, IComposable, IDisposable
{
    protected ComposableBase(PartFactory parts)
    {
        Compositing = parts.Make<CompositingSettings>();
        Mask = parts.Make<MaskSettings>();
        TextureModifierManager = parts.Make<PrefabManager>();
        ModifierManager = parts.Make<PrefabManager>();
        SelectedOutput = parts.Value<int>();
        TextureResolution = parts.Make<TextureResolution>();
    }

    public CompositingSettings Compositing { get; set; }
    public MaskSettings Mask { get; set; }
    // The number of the output, from 1. The outputs never move. 0 for an item that is not in the root stack.
    public GenericValue<int> SelectedOutput { get; set; }
    public PrefabManager TextureModifierManager { get; set; }
    public PrefabManager ModifierManager { get; set; }
    // The resolution of the picture that an entity wears. A worn composable renders whole, not tiled.
    public TextureResolution TextureResolution { get; set; }

    [ObservableProperty]
    private bool textureModifierIsExpanded = true;

    [ObservableProperty]
    private bool modifierIsExpanded = true;

    public virtual void Dispose()
    {
        TextureModifierManager.Dispose();
        ModifierManager.Dispose();
    }
}
