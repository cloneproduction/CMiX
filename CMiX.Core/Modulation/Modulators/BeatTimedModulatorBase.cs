// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Windows.Input;
using CMiX.Core.Animations;
using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CMiX.Core.Undo;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Core.Modulation.Modulators
{
    // A modulator that follows the master beat: a beat index, a center and a width, and the steps.
    public abstract class BeatTimedModulatorBase : ModulatorBase, IDisposable, IBeatTimedModulator
    {
        protected BeatTimedModulatorBase(PrefabService prefabService,
                                         MasterBeat masterBeat,
                                         GenericValue<int> beatIndex,
                                         GenericValue<float> center,
                                         GenericValue<float> width,
                                         Easing easing,
                                         BeatSteps beatSteps,
                                         UndoManager undoManager)
            : base(prefabService)
        {
            BeatIndex = beatIndex;
            Easing = easing;
            BeatSteps = beatSteps;
            Center = center;
            Width = width;

            ResetCommand = new RelayCommand(Reset);
            MultiplyCommand = new RelayCommand(Multiply);
            DivideCommand = new RelayCommand(Divide);

            _undoManager = undoManager;

            _onBPMChanged = (s, e) =>
            {
                if (e.PropertyName != nameof(GenericValue<int>.Value) && e.PropertyName != nameof(MasterBeat.Periods))
                    return;

                OnPropertyChanged(nameof(BPM));
                UpdateAnimatedDouble();
            };
            BeatIndex.PropertyChanged += _onBPMChanged;

            MasterBeat = masterBeat;
        }

        private readonly System.ComponentModel.PropertyChangedEventHandler _onBPMChanged;
        private readonly UndoManager _undoManager;

        public ICommand ResetCommand { get; set; }
        public ICommand MultiplyCommand { get; set; }
        public ICommand DivideCommand { get; set; }
        public GenericValue<int> BeatIndex { get; set; }

        public GenericValue<float> Center { get; set; }
        public GenericValue<float> Width { get; set; }

        public Easing Easing { get; set; }

        public BeatSteps BeatSteps { get; set; }

        protected void PopulateBeatModel(IBeatTimedModulatorModel model)
        {
            PopulateBaseModel(model);
            model.Easing = (EasingModel)Easing.ToModel();
            model.BeatIndex = (GenericValueModel<int>)BeatIndex.ToModel();
            model.BeatSteps = (BeatStepsModel)BeatSteps.ToModel();
        }

        protected void LoadBeatModel(IBeatTimedModulatorModel model)
        {
            LoadBaseModel(model);
            Easing.FromModel(model.Easing);
            BeatIndex.FromModel(model.BeatIndex);
            BeatSteps.FromModel(model.BeatSteps);
        }

        private void OnResync(object sender, EventArgs e)
        {
            BeatSteps.CurrentStepIndex = 0;
            _stepAdvanced = true;
        }

        private bool _stepAdvanced;

        private void OnBeatPulse(object sender, EventArgs e)
        {
            if (_animatedDouble == null) return;
            double current = _animatedDouble.AnimationPosition;

            if (current >= 0.5 && !_stepAdvanced)
            {
                BeatSteps.CurrentStepIndex++;
                _stepAdvanced = true;
            }
            else if (current < 0.5)
            {
                _stepAdvanced = false;
            }
        }

        private IAnimatedDouble _animatedDouble;
        public IAnimatedDouble AnimatedDouble
        {
            get => _animatedDouble;
            set
            {
                if (_animatedDouble != null)
                    _animatedDouble.PositionChanged -= OnBeatPulse;
                _animatedDouble = value;
                if (_animatedDouble != null)
                    _animatedDouble.PositionChanged += OnBeatPulse;
                OnPropertyChanged();
            }
        }

        private void UpdateAnimatedDouble()
        {
            if (_masterBeat?.AnimatedDoubleProvider == null) return;
            int index = BeatIndex.Value + _masterBeat.BeatIndex.Value;
            var resolved = _masterBeat.AnimatedDoubleProvider(index);

            if (ReferenceEquals(resolved, _animatedDouble)) return;
            AnimatedDouble = resolved;
        }

        private MasterBeat _masterBeat;
        public MasterBeat MasterBeat
        {
            get => _masterBeat;
            set
            {
                if (_masterBeat != null)
                {
                    _masterBeat.BeatIndex.PropertyChanged -= _onBPMChanged;
                    _masterBeat.PropertyChanged -= _onBPMChanged;
                    _masterBeat.Resync.Click -= OnResync;
                }
                _masterBeat = value;
                if (_masterBeat != null)
                {
                    _masterBeat.BeatIndex.PropertyChanged += _onBPMChanged;
                    _masterBeat.PropertyChanged += _onBPMChanged;
                    _masterBeat.Resync.Click += OnResync;
                    UpdateAnimatedDouble();
                }
                OnPropertyChanged(nameof(BPM));
            }
        }

        public float BPM
        {
            get
            {
                var periods = MasterBeat.Periods;
                var index = Math.Clamp(BeatIndex.Value + MasterBeat.BeatIndex.Value, 0, periods.Length - 1);
                return BeatHelper.CalculateBPM(periods[index]);
            }
        }

        private const int MaxIndex = 4;
        private const int MinIndex = -4;

        public void Reset() => _undoManager.RecordAsOneStep(this, () => BeatIndex.Value = 0);

        public void Multiply() => _undoManager.RecordAsOneStep(this, () =>
        {
            if (BeatIndex.Value > MinIndex)
                BeatIndex.Value--;
        });

        public void Divide() => _undoManager.RecordAsOneStep(this, () =>
        {
            if (BeatIndex.Value < MaxIndex)
                BeatIndex.Value++;
        });

        public virtual void Dispose()
        {
            BeatIndex.PropertyChanged -= _onBPMChanged;
            if (_masterBeat != null)
            {
                _masterBeat.BeatIndex.PropertyChanged -= _onBPMChanged;
                _masterBeat.PropertyChanged -= _onBPMChanged;
                _masterBeat.Resync.Click -= OnResync;
            }
            AnimatedDouble = null;
        }
    }
}
