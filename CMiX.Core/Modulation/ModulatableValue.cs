// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Windows.Input;
using CMiX.Core.Persistence;
using CMiX.Core.BaseControls;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Undo;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Core.Modulation
{
    public partial class ModulatableValue<T> : ObservableObject, IControl, IHasParts, IModulatorBindable, IDraggable
    {
        public ModulatableValue(GenericValue<T> value,
                                GenericValue<Guid?> modulatorID,
                                GenericValue<string> boundOutputName,
                                TransactionManager transactions)
        {
            ValueSource = value;
            ModulatorIDSource = modulatorID;
            BoundOutputNameSource = boundOutputName;
            _transactions = transactions;

            ValueSource.PropertyChanged += (s, e) => { if (e.PropertyName == nameof(GenericValue<T>.Value)) OnPropertyChanged(nameof(Value)); };
            ModulatorIDSource.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName != nameof(GenericValue<Guid?>.Value))
                    return;
                OnPropertyChanged(nameof(ModulatorID));

                // BoundModulator comes from ModulatorID, so each change of ModulatorID notifies it.
                OnPropertyChanged(nameof(BoundModulator));
                OnPropertyChanged(nameof(IsModulated));
                ResetCommand.NotifyCanExecuteChanged();
            };
            BoundOutputNameSource.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName != nameof(GenericValue<string>.Value))
                    return;
                OnPropertyChanged(nameof(BoundOutputName));
                OnPropertyChanged(nameof(IsModulated));
            };
        }

        private readonly TransactionManager _transactions;

        public Guid ID { get; set; } = Guid.NewGuid();
        public string Label
        {
            get => ValueSource.Label;
            set => ValueSource.Label = value;
        }

        public ModulatableValue<T> Labeled(string name) { Label = LabelText.Of(name); return this; }

        public GenericValue<T> ValueSource { get; set; }
        public GenericValue<Guid?> ModulatorIDSource { get; set; }

        public GenericValue<string> BoundOutputNameSource { get; set; }

        public bool IsMomentary
        {
            get => ValueSource.IsMomentary;
            set => ValueSource.IsMomentary = value;
        }

        public IValueDrag BeginDrag() => ValueSource.BeginDrag();

        public T Value
        {
            get => ValueSource.Value;
            set => ValueSource.Value = value;
        }

        public Guid? ModulatorID
        {
            get => ModulatorIDSource.Value;
            set => ModulatorIDSource.Value = value;
        }

        public string BoundOutputName
        {
            get => BoundOutputNameSource.Value;
            set => BoundOutputNameSource.Value = value;
        }

        public IModulator BoundModulator =>
            ModulatorID is { } id ? ModulatorLookup?.Invoke(id) : null;

        public bool IsModulated => BoundModulator is not null && !string.IsNullOrEmpty(BoundOutputName);

        public Func<Guid, IModulator> ModulatorLookup { get; set; }

        bool IModulatorBindable.CanBind(IModulatorOutput output) => output is ModulatorOutput<T>;

        [RelayCommand]
        private void SetModulator(ModulatorOutputSelection selection)
        {
            using (_transactions.Begin())
            {
                ModulatorID = selection?.Modulator?.ID;
                BoundOutputName = selection?.Output?.Name;
            }
        }

        ICommand IModulatorBindable.SetModulatorCommand => SetModulatorCommand;

        [RelayCommand(CanExecute = nameof(CanReset))]
        private void Reset() => ValueSource.Reset();

        private bool CanReset() => ModulatorID is null;

        IEnumerable<ControlPart> IHasParts.Parts => new ControlPart[]
        {
            new(nameof(Value), ValueSource),
            new(nameof(ModulatorID), ModulatorIDSource),
            new(nameof(BoundOutputName), BoundOutputNameSource),
        };

        public IControlModel ToModel() => new ModulatableValueModel<T>
        {
            Value = (GenericValueModel<T>)ValueSource.ToModel(),
            ModulatorID = (GenericValueModel<Guid?>)ModulatorIDSource.ToModel(),
            BoundOutputName = (GenericValueModel<string>)BoundOutputNameSource.ToModel()
        };

        public void FromModel(IControlModel model)
        {
            var m = (ModulatableValueModel<T>)model;
            ValueSource.FromModel(m.Value);
            ModulatorIDSource.FromModel(m.ModulatorID);
            BoundOutputNameSource.FromModel(m.BoundOutputName);
        }
    }
}
