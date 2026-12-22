// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Sources;

// The base of a source that one shader draws.
public abstract partial class TextureSourceShaderBase : TextureShaderBase, ITextureSource, IComposable
{
    protected TextureSourceShaderBase(PartFactory parts) : base(parts)
    {
        Compositing = parts.Make<CompositingSettings>();
        Mask = parts.Make<MaskSettings>();
        TextureModifierManager = parts.Make<PrefabManager>();
        ModifierManager = parts.Make<PrefabManager>();
        SelectedOutput = parts.Value<int>();
        TextureResolution = parts.Make<TextureResolution>();
    }

    public override void Dispose()
    {
        base.Dispose();
        TextureModifierManager.Dispose();
        ModifierManager.Dispose();
    }

    public CompositingSettings Compositing { get; set; }
    public MaskSettings Mask { get; set; }
    // The number of the output, from 1. 0 for an item that is not in the root stack.
    public GenericValue<int> SelectedOutput { get; set; }
    public PrefabManager TextureModifierManager { get; set; }
    public PrefabManager ModifierManager { get; set; }
    public TextureResolution TextureResolution { get; set; }

    // A source at the composition resolution draws the tile of this peer.
    public TextureSpace TextureSpace
    {
        get
        {
            if (TextureResolution.UseCompositionResolution.Value)
                return TextureSpace.Tile;
            return TextureSpace.Composition;
        }
    }

    [ObservableProperty]
    private bool resolutionIsExpanded;
}
