// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    public partial class Blend : ObservableObject, IControl, IBlendable
    {
        public Blend(GenericValue<bool> isEnabled,
                     GenericValue<BlendMode> blendMode,
                     GenericValue<float> opacity)
        {
            IsEnabled = isEnabled;
            BlendMode = blendMode;
            Opacity = opacity;
        }

        public Guid ID { get; set; } = Guid.NewGuid();
        public GenericValue<bool> IsEnabled { get; set; }
        public GenericValue<BlendMode> BlendMode { get; set; }
        public GenericValue<float> Opacity { get; set; }

        [ObservableProperty]
        private bool isExpanded = false;

        public IControlModel ToModel() => new BlendModel
        {
            ID = ID,
            IsEnabled = (GenericValueModel<bool>)IsEnabled.ToModel(),
            BlendMode = (GenericValueModel<BlendMode>)BlendMode.ToModel(),
            Opacity = (GenericValueModel<float>)Opacity.ToModel()
        };

        public void FromModel(IControlModel model)
        {
            var m = (BlendModel)model;
            ID = m.ID;
            IsEnabled.FromModel(m.IsEnabled);
            BlendMode.FromModel(m.BlendMode);
            Opacity.FromModel(m.Opacity);
        }
    }
}
