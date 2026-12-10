// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using CMiX.Core.Prefabs;
using CMiX.Core.BaseControls;
using CMiX.Core.Networking;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Animations
{
    public class BeatSteps : ObservableObject, IControl, IHasParts
    {
        public BeatSteps(ValueSyncFactory newSync, ControlRegistry registry)
        {
            for (int i = 0; i < BeatStepsModel.DefaultStepCount; i++)
                Steps.Add(new GenericValue<bool>(newSync(), registry));
        }
        public Guid ID { get; set; } = Guid.NewGuid();

        public ObservableCollection<GenericValue<bool>> Steps { get; } = new();

        private int _currentStepIndex;
        public int CurrentStepIndex
        {
            get => _currentStepIndex;
            set
            {
                _currentStepIndex = Steps.Count == 0 ? 0 : value % Steps.Count;
                OnPropertyChanged();
            }
        }

        IEnumerable<ControlPart> IHasParts.Parts => Steps.Select((step, i) => new ControlPart($"{nameof(Steps)}.{i + 1}", step));

        public IControlModel ToModel() => new BeatStepsModel
        {
            ID = ID,
            Steps = Steps.Select(s => (GenericValueModel<bool>)s.ToModel()).ToList()
        };

        public void FromModel(IControlModel model)
        {
            var m = (BeatStepsModel)model;
            ID = m.ID;
            for (int i = 0; i < Steps.Count && i < m.Steps.Count; i++)
                Steps[i].FromModel(m.Steps[i]);
        }
    }
}
