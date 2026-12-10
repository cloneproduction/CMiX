// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Materials
{
    public partial class Material : ObservableObject, IPrefab
    {
        public Material(PrefabService prefabService,
                        MaterialSettings materialSettings)
        {
            PrefabService = prefabService;
            MaterialSettings = materialSettings;
        }

        public Guid ID { get; set; } 
        public MaterialSettings MaterialSettings { get; set; }
        public PrefabService PrefabService { get; set; }

        [ObservableProperty]
        private bool isExpanded = true;

        public IControlModel ToModel() => new MaterialModel
        {
            ID = ID,
            PrefabService = (PrefabServiceModel)PrefabService.ToModel(),
            MaterialSettings = (MaterialSettingsModel)MaterialSettings.ToModel()
        };

        public void FromModel(IControlModel model)
        {
            var m = (MaterialModel)model;
            ID = m.ID;
            PrefabService.FromModel(m.PrefabService);
            MaterialSettings.FromModel(m.MaterialSettings);
        }
    }
}
