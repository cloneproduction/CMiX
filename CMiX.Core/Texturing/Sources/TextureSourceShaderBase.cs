// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Prefabs.Managers;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Sources
{
    // The base of a source that one shader draws.
    public abstract partial class TextureSourceShaderBase : TextureShaderBase, ITextureSource
    {
        protected TextureSourceShaderBase(PartFactory parts) : base(parts)
        {
            TextureModifierManager = parts.Make<PrefabManager>();
            TextureResolution = parts.Make<TextureResolution>();
        }

        public override void Dispose()
        {
            base.Dispose();
            TextureModifierManager.Dispose();
        }

        public PrefabManager TextureModifierManager { get; set; }
        public TextureResolution TextureResolution { get; set; }

        [ObservableProperty]
        private bool resolutionIsExpanded;
    }
}
