// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Sources;
using CMiX.Core.Transformation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    public abstract partial class TextureFilterBase : TextureShaderBase, ITextureFilter
    {
        protected TextureFilterBase(PartFactory parts) : base(parts)
        {
            Blend = parts.Make<Blend>();
            SampleMode = parts.Value<SampleMode>();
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
            Modulators.AddReadByOwner(new[] { Blend.Opacity });
            base.FromModel(model);
        }

        public Blend Blend { get; set; }
        public GenericValue<SampleMode> SampleMode { get; set; }
        public SamplerState SamplerState { get; set; }

        // The selectors that hold the textures this filter reads.
        public virtual IEnumerable<PrefabManager> TextureSelectors => Enumerable.Empty<PrefabManager>();

        // Every selector refuses a texture that would make this filter read itself.
        protected void RefuseLoops()
        {
            foreach (var selector in TextureSelectors)
                selector.CanAddExistingItem = control => control is not ITextureSource texture || !TextureLoopRules.WouldLoop(this, texture);
        }

        [ObservableProperty]
        private bool blendIsExpanded;
    }
}
