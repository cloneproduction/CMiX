// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Curves;
using CMiX.Core.Factories;
using CMiX.Core.Tempo;
using CMiX.Core.Undo;

namespace CMiX.Core.Modulation.Modulators
{
    // Plays a curve over a beat length of the master beat. Loop plays it again and again. Once plays it one time after Play.
    public class CurveModulator : BeatTimedModulatorBase
    {
        public CurveModulator(PartFactory parts, MasterBeat masterBeat, TransactionManager transactions)
            : base(parts, masterBeat, transactions)
        {
            Curve = parts.Value<Curve>().Labeled(nameof(Curve));
            Mode = parts.Value<CurvePlayMode>().Labeled(nameof(Mode));
            Timebase = parts.Value<CurveTimebase>().Labeled(nameof(Timebase));
            Seconds = parts.Value<float>().Labeled(nameof(Seconds));
            Play = parts.Make<CMiXButton>();
        }

        public GenericValue<Curve> Curve { get; set; }
        public GenericValue<CurvePlayMode> Mode { get; set; }
        public GenericValue<CurveTimebase> Timebase { get; set; }
        public GenericValue<float> Seconds { get; set; }
        public CMiXButton Play { get; set; }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[] { new ModulatorOutput<float>("Value") };
    }
}
