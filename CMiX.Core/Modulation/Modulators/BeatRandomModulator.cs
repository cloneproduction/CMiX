// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Animations;
using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CMiX.Core.Undo;

namespace CMiX.Core.Modulation.Modulators
{
    public class BeatRandomModulator : BeatTimedModulatorBase
    {
        public BeatRandomModulator(PrefabService prefabService,
                                   MasterBeat masterBeat,
                                   GenericValue<int> beatIndex,
                                   GenericValue<float> center,
                                   GenericValue<float> width,
                                   Easing easing,
                                   BeatSteps beatSteps,
                                   UndoManager undoManager)
            : base(prefabService, masterBeat, beatIndex, center, width, easing, beatSteps, undoManager)
        {
        }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[] { new ModulatorOutput<float>("Value") };

        public override IControlModel ToModel()
        {
            var model = new BeatRandomModulatorModel
            {
                Center = (GenericValueModel<float>)Center.ToModel(),
                Width = (GenericValueModel<float>)Width.ToModel()
            };
            PopulateBeatModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (BeatRandomModulatorModel)model;
            LoadBeatModel(m);
            Center.FromModel(m.Center);
            Width.FromModel(m.Width);
        }
    }
}
