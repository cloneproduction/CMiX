// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Sources;
using CMiX.Core.Transformation;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters;

public abstract partial class TextureFilterBase : TextureShaderBase, ITextureFilter
{
    protected TextureFilterBase(PartFactory parts) : base(parts)
    {
        Blend = parts.Make<Blend>();
        SampleMode = parts.Value<SampleMode>().Labeled(nameof(SampleMode));
        SamplerState = parts.Make<SamplerState>();
    }

    public override void Dispose()
    {
        base.Dispose();
        foreach (var selector in TextureSelectors)
            selector.Dispose();
    }

    public override void FromModel(IControlModel model)
    {
        Modulators.AddOutsidePins([Blend.Opacity]);
        RefuseLoops();
        base.FromModel(model);
    }

    public Blend Blend { get; }
    public GenericValue<SampleMode> SampleMode { get; }
    public SamplerState SamplerState { get; }

    // The selectors that hold the textures this filter reads.
    public virtual IEnumerable<PrefabManager> TextureSelectors => [];

    // Every selector refuses a texture that would make this filter read itself.
    private void RefuseLoops()
    {
        foreach (var selector in TextureSelectors)
            selector.CanAddExistingItem = control => control is not ITextureSource texture || !TextureLoopRules.WouldLoop(this, texture);
    }

    [ObservableProperty]
    private bool blendIsExpanded;
}
