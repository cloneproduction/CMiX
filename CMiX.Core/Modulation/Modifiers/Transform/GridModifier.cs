// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Transformation.Modifiers;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(LightEntity))]
    [ModifierPanel(typeof(Entity))]
    public class GridModifier : Modifier, ISpreadableModifier3, IHasParts
    {
        public GridModifier(PrefabService prefabService,
                            ModulatorHost modulators,
                            ControlRepository controlRepository,
                            ModulatableValue<int> countX, ModulatableValue<int> countY, ModulatableValue<int> countZ,
                            ModulatableValue<float> widthX, ModulatableValue<float> widthY, ModulatableValue<float> widthZ,
                            ModulatableValue<float> phaseX, ModulatableValue<float> phaseY, ModulatableValue<float> phaseZ)
            : base(prefabService, modulators, controlRepository, new IModulatorBindable[] { countX, countY, countZ })
        {
            Count = new ModulatableInteger3(countX, countY, countZ).Labeled(nameof(Count));
            Width = new ModulatableVector3(widthX, widthY, widthZ).Labeled(nameof(Width));
            Phase = new ModulatableVector3(phaseX, phaseY, phaseZ).Labeled(nameof(Phase));
            Bindables = new List<ModulatableValue<float>> { widthX, widthY, widthZ, phaseX, phaseY, phaseZ };
        }

        public ModulatableVector3 Width { get; }
        public ModulatableVector3 Phase { get; }
        public ModulatableInteger3 Count { get; }

        IEnumerable<ControlPart> IHasParts.Parts => new ControlPart[]
        {
            new(nameof(GridModifierModel.CountX), Count.X),
            new(nameof(GridModifierModel.CountY), Count.Y),
            new(nameof(GridModifierModel.CountZ), Count.Z),
        };

        // The model holds the three counts by their own names.
        public override IControlModel ToModel() => (GridModifierModel)base.ToModel() with
        {
            CountX = (ModulatableValueModel<int>)Count.X.ToModel(),
            CountY = (ModulatableValueModel<int>)Count.Y.ToModel(),
            CountZ = (ModulatableValueModel<int>)Count.Z.ToModel()
        };

        public override void FromModel(IControlModel model)
        {
            base.FromModel(model);
            var m = (GridModifierModel)model;
            Count.X.FromModel(m.CountX);
            Count.Y.FromModel(m.CountY);
            Count.Z.FromModel(m.CountZ);
        }
    }
}
