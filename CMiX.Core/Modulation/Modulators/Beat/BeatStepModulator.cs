// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tempo;
using CMiX.Core.Transactions;

namespace CMiX.Core.Modulation.Modulators
{
    // A modulator on the beat with a list of values. The user adds, removes and moves the BeatSteps
    // of the StepManager.
    public class BeatStepModulator : BeatTimedModulatorBase
    {
        public BeatStepModulator(PartFactory parts, MasterBeat masterBeat, TransactionManager transactions)
            : base(parts, masterBeat, transactions)
        {
            StepManager = parts.Make<PrefabManager>();
        }

        public PrefabManager StepManager { get; set; }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[] {
            new ModulatorOutput<float>("Value"),
            new ModulatorOutput<bool>("Gate"),
        };

        public override void Dispose()
        {
            base.Dispose();
            StepManager.Dispose();
        }
    }
}
