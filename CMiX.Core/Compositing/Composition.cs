// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Core.Texturing;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Compositing
{
    public partial class Composition : ControlBase, IPrefab, ITextureModifiable, IModifiable, IDisposable, IComposable
    {
        public Composition(PrefabService prefabService,
                           PrefabManager prefabManager,
                           PrefabManager textureModifierManager,
                           PrefabManager modifierManager,
                           GenericValue<int> selectedOutput,
                           CompositingSettings compositingSettings,
                           MaskSettings maskSettings,
                           Project project)
        {
            ID = prefabService.ID;
            PrefabService = prefabService;
            SelectedOutput = selectedOutput;
            LayerManager = prefabManager;
            Compositing = compositingSettings;
            Mask = maskSettings;
            ModifierManager = modifierManager;
            TextureModifierManager = textureModifierManager;
            Project = project;

            SelectedOutput.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(GenericValue<int>.Value))
                    OnPropertyChanged(nameof(SelectedOutputMapping));
            };
        }

        public PrefabService PrefabService { get; set; }
        public PrefabManager LayerManager { get; set; }
        public PrefabManager TextureModifierManager { get; set; }
        // The number of the output, from 1. The outputs never move.
        public GenericValue<int> SelectedOutput { get; set; }
        public PrefabManager ModifierManager { get; set; }
        public CompositingSettings Compositing { get; set; }
        public Project Project { get; }

        public MaskSettings Mask { get; set; }

        public OutputMapping SelectedOutputMapping
        {
            get => Project.OutputMappingManager.Items.ElementAtOrDefault(SelectedOutput.Value - 1);
            set => SelectedOutput.Value = Project.OutputMappingManager.Items.ToList().IndexOf(value) + 1;
        }

        [ObservableProperty]
        private bool textureModifierIsExpanded = true;

        [ObservableProperty]
        private bool modifierIsExpanded = true;

        [ObservableProperty]
        private bool outputSettingsIsExpanded = true;

        public override void FromModel(IControlModel model)
        {
            base.FromModel(model);

            ModifierManager.CompositionID = ID;
            TextureModifierManager.CompositionID = ID;
            LayerManager.CompositionID = ID;
        }

        public void Dispose()
        {
            LayerManager.Dispose();
            TextureModifierManager.Dispose();
            ModifierManager.Dispose();
        }
    }
}
