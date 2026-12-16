// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Sources
{
    [SourceCategory(SourceCategory.Media)]
    public abstract partial class TextureSourceBase : Item, ITextureModifiable, IModulatable, IDisposable
    {
        protected TextureSourceBase(PartFactory parts)
        {
            TextureModifierManager = parts.Make<PrefabManager>();
            Modulators = parts.MakeModulators();
        }

        public PrefabManager TextureModifierManager { get; set; }
        public ModulatorHost Modulators { get; }
        public PrefabManager ModulatorManager => Modulators.Manager;

        // A media source draws the whole picture.
        public TextureSpace TextureSpace => TextureSpace.Composition;

        [ObservableProperty]
        private bool isExpanded = true;

        public void Dispose()
        {
            TextureModifierManager.Dispose();
            Modulators.Dispose();
        }
    }
}
