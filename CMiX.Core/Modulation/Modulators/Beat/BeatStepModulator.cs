// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tempo;
using CMiX.Core.Undo;

namespace CMiX.Core.Modulation.Modulators
{
    // A modulator on the beat with a list of values. The user adds, removes and moves the BeatSteps
    // of the StepManager. The current step moves on at the middle of each beat and starts again at a Resync.
    public class BeatStepModulator : BeatTimedModulatorBase
    {
        public BeatStepModulator(PartFactory parts, MasterBeat masterBeat, TransactionManager transactions)
            : base(parts, masterBeat, transactions)
        {
            BeatSteps = parts.Make<BeatSteps>();
            StepManager = parts.Make<PrefabManager>();
            _resyncSource = masterBeat;
            masterBeat.Resync.Click += OnResync;
        }

        private readonly MasterBeat _resyncSource;
        private bool _stepAdvanced;

        public BeatSteps BeatSteps { get; set; }
        public PrefabManager StepManager { get; set; }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[] {
            new ModulatorOutput<float>("Value"),
            new ModulatorOutput<bool>("Gate"),
        };

        protected override void OnAnimatedDoubleChanged(IAnimatedDouble oldBeat, IAnimatedDouble newBeat)
        {
            if (oldBeat != null)
                oldBeat.PositionChanged -= OnBeatPulse;
            if (newBeat != null)
                newBeat.PositionChanged += OnBeatPulse;
        }

        private void OnResync(object sender, EventArgs e)
        {
            BeatSteps.CurrentStepIndex = 0;
            _stepAdvanced = true;
        }

        private void OnBeatPulse(object sender, EventArgs e)
        {
            if (AnimatedDouble == null)
                return;

            var current = AnimatedDouble.AnimationPosition;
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

        public override void Dispose()
        {
            _resyncSource.Resync.Click -= OnResync;
            base.Dispose();
            StepManager.Dispose();
        }
    }
}
