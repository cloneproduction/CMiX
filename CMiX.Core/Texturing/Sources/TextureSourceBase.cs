// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Sources
{
    public abstract partial class TextureSourceBase : ControlBase, ITextureModifiable, IModulatable, IHasCompositionID, IDisposable
    {
        protected TextureSourceBase(PrefabService prefabService,
                                    PrefabManager textureModifierManager,
                                    ModulatorHost modulators,
                                    GenericValue<bool> useCompositionResolution)
        {
            PrefabService = prefabService;
            TextureModifierManager = textureModifierManager;
            Modulators = modulators;
            UseCompositionResolution = useCompositionResolution;
        }

        public PrefabService PrefabService { get; set; }
        public PrefabManager TextureModifierManager { get; set; }
        public ModulatorHost Modulators { get; }
        public PrefabManager ModulatorManager => Modulators.Manager;
        public GenericValue<bool> UseCompositionResolution { get; set; }

        private Guid _compositionID;
        public Guid CompositionID
        {
            get => _compositionID;
            set
            {
                _compositionID = value;
                TextureModifierManager.CompositionID = value;
                Modulators.Manager.CompositionID = value;
            }
        }

        [ObservableProperty]
        private bool isExpanded = true;

        public void Dispose()
        {
            TextureModifierManager.Dispose();
            Modulators.Dispose();
        }
    }
}
