// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Rendering.Lights
{
    public partial class LightEntity : ControlBase, IPrefab, IModifiable, IHasCompositionID, IDisposable
    {
        public LightEntity(PrefabService prefabService,
                           LightSettings settings,
                           TransformSRT transformSRT,
                           PrefabManager modifierManager)
        {
            ID = prefabService.ID;
            PrefabService = prefabService;
            TransformSRT = transformSRT;
            Settings = settings;
            ModifierManager = modifierManager;
        }

        public PrefabService PrefabService { get; set; }
        public LightSettings Settings { get; set; }
        public PrefabManager ModifierManager { get; set; }
        public TransformSRT TransformSRT { get; set; }

        private Guid _compositionID;
        public Guid CompositionID
        {
            get => _compositionID;
            set
            {
                _compositionID = value;
                ModifierManager.CompositionID = value;
            }
        }

        [ObservableProperty]
        private bool transformSRTIsExpanded = true;

        [ObservableProperty]
        private bool modifierManagerIsExpanded = true;

        [ObservableProperty]
        private bool settingsIsExpanded = true;

        public void Dispose()
        {
            ModifierManager.Dispose();
        }
    }
}
