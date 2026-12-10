// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Materials
{
    public partial class Material : ObservableObject, IControl
    {
        public Material(MaterialSettings materialSettings)
        {
            MaterialSettings = materialSettings;
        }

        public Guid ID { get; set; } 
        public MaterialSettings MaterialSettings { get; set; }

        [ObservableProperty]
        private bool isExpanded = true;

        public IControlModel ToModel() => new MaterialModel
        {
            ID = ID,
            MaterialSettings = (MaterialSettingsModel)MaterialSettings.ToModel()
        };

        public void FromModel(IControlModel model)
        {
            var m = (MaterialModel)model;
            ID = m.ID;
            MaterialSettings.FromModel(m.MaterialSettings);
        }
    }
}
