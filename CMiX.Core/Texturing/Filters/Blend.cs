// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    public partial class Blend : ObservableObject, IControl, IBlendable
    {
        public Blend(GenericValue<BlendMode> blendMode,
                     GenericValue<float> opacity)
        {
            BlendMode = blendMode;
            Opacity = opacity;
        }

        public Guid ID { get; set; } = Guid.NewGuid();
        public GenericValue<BlendMode> BlendMode { get; set; }
        public GenericValue<float> Opacity { get; set; }

        [ObservableProperty]
        private bool isExpanded = false;

        public IControlModel ToModel() => new BlendModel
        {
            ID = ID,
            BlendMode = (GenericValueModel<BlendMode>)BlendMode.ToModel(),
            Opacity = (GenericValueModel<float>)Opacity.ToModel()
        };

        public void FromModel(IControlModel model)
        {
            var m = (BlendModel)model;
            ID = m.ID;
            BlendMode.FromModel(m.BlendMode);
            Opacity.FromModel(m.Opacity);
        }
    }
}
