// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Sources;

[SourceCategory(SourceCategory.Media)]
public abstract partial class TextureSourceBase : Item, ITextureSource, IComposable, IModulatable, IDisposable
{
    protected TextureSourceBase(PartFactory parts)
    {
        Compositing = parts.Make<CompositingSettings>();
        Mask = parts.Make<MaskSettings>();
        TextureModifierManager = parts.Make<PrefabManager>();
        ModifierManager = parts.Make<PrefabManager>();
        SelectedOutput = parts.Value<int>();
        Modulators = parts.MakeModulators();
    }

    public CompositingSettings Compositing { get; set; }
    public MaskSettings Mask { get; set; }
    // The number of the output, from 1. 0 for an item that is not in the root stack.
    public GenericValue<int> SelectedOutput { get; set; }
    public PrefabManager TextureModifierManager { get; set; }
    public PrefabManager ModifierManager { get; set; }
    public ModulatorHost Modulators { get; }
    public PrefabManager ModulatorManager => Modulators.Manager;

    // A media source draws the whole picture.
    public TextureSpace TextureSpace => TextureSpace.Composition;

    [ObservableProperty]
    private bool isExpanded = true;

    public void Dispose()
    {
        TextureModifierManager.Dispose();
        ModifierManager.Dispose();
        Modulators.Dispose();
    }
}
