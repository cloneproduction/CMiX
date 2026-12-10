// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Sources
{
    public abstract partial class TextureSourceBase : Item, ITextureModifiable, IModulatable, IDisposable
    {
        protected TextureSourceBase(PrefabManager textureModifierManager,
                                    ModulatorHost modulators,
                                    GenericValue<bool> useCompositionResolution)
        {
            TextureModifierManager = textureModifierManager;
            Modulators = modulators;
            UseCompositionResolution = useCompositionResolution;
        }

        public PrefabManager TextureModifierManager { get; set; }
        public ModulatorHost Modulators { get; }
        public PrefabManager ModulatorManager => Modulators.Manager;
        public GenericValue<bool> UseCompositionResolution { get; set; }

        [ObservableProperty]
        private bool isExpanded = true;

        public void Dispose()
        {
            TextureModifierManager.Dispose();
            Modulators.Dispose();
        }
    }
}
