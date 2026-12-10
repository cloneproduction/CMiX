// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;
using CMiX.Core.Persistence;

namespace CMiX.Core.BaseControls
{
    // A control that saves and loads the properties that it shares with its model.
    public abstract class ControlBase : ObservableObject, IControl
    {
        public Guid ID { get; set; } = Guid.NewGuid();

        public virtual IControlModel ToModel() => ModelMapper.Save(this);

        public virtual void FromModel(IControlModel model) => ModelMapper.Load(this, model);
    }
}
