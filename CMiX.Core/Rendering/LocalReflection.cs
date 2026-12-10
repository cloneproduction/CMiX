// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Rendering
{
    public partial class LocalReflection : ObservableObject, IControl
    {
        public LocalReflection(GenericValue<bool> isEnabled)
        {
            IsEnabled = isEnabled;
        }

        public Guid ID { get; set; }
        public GenericValue<bool> IsEnabled { get; set; }

        [ObservableProperty]
        private bool isExpanded = true;

        public IControlModel ToModel() => new LocalReflectionModel
        {
            ID = ID,
            IsEnabled = (GenericValueModel<bool>)IsEnabled.ToModel()
        };

        public void FromModel(IControlModel model)
        {
            var m = (LocalReflectionModel)model;
            ID = m.ID;
            IsEnabled.FromModel(m.IsEnabled);
        }
    }
}
