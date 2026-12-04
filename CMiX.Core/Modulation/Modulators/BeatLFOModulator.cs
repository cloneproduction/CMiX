// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Animations;
using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CMiX.Core.Undo;

namespace CMiX.Core.Modulation.Modulators
{
    // An LFO whose period is a beat of the master beat, not a time in seconds.
    public class BeatLFOModulator : BeatTimedModulatorBase
    {
        public BeatLFOModulator(PrefabService prefabService,
                                MasterBeat masterBeat,
                                GenericValue<int> beatIndex,
                                GenericValue<float> center,
                                GenericValue<float> width,
                                Easing easing,
                                Quantize quantize,
                                BeatSteps beatSteps,
                                UndoManager undoManager)
            : base(prefabService, masterBeat, beatIndex, center, width, easing, beatSteps, undoManager)
        {
            Quantize = quantize;
        }

        public Quantize Quantize { get; set; }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[] { new ModulatorOutput<float>("Value") };

        public override IControlModel ToModel()
        {
            var model = new BeatLFOModulatorModel
            {
                Quantize = (QuantizeModel)Quantize.ToModel(),
                Center = (GenericValueModel<float>)Center.ToModel(),
                Width = (GenericValueModel<float>)Width.ToModel()
            };
            PopulateBeatModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (BeatLFOModulatorModel)model;
            LoadBeatModel(m);
            Quantize.FromModel(m.Quantize);
            Center.FromModel(m.Center);
            Width.FromModel(m.Width);
        }
    }
}
