// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Rendering.Lights;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(LightEntity))]
    [ModifierPanel(typeof(Entity))]
    public class GridModifier : Modifier
    {
        public GridModifier(PartFactory parts, ModulatorHost modulators)
            : base(modulators, Array.Empty<IModulatorBindable>())
        {
            Count = new ModulatableInteger3(parts).Labeled(nameof(Count));
            Width = parts.Make<ModulatableVector3>().Labeled(nameof(Width));
            Phase = parts.Make<ModulatableVector3>().Labeled(nameof(Phase));
            Modulators.Add(Count.Bindables);
            Bindables = new List<ModulatableValue<float>> { Width.X, Width.Y, Width.Z, Phase.X, Phase.Y, Phase.Z };
        }

        public ModulatableVector3 Width { get; }
        public ModulatableVector3 Phase { get; }
        public ModulatableInteger3 Count { get; }

        // The model holds the three counts by these names.
        public ModulatableValue<int> CountX => Count.X;
        public ModulatableValue<int> CountY => Count.Y;
        public ModulatableValue<int> CountZ => Count.Z;
    }
}
