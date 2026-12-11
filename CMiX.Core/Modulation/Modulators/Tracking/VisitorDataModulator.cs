// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modulators
{
    [ModulatorCategory(ModulatorCategory.External)]
    public class VisitorDataModulator : ModulatorBase
    {
        public VisitorDataModulator(PartFactory parts)
        {
            Count = parts.Value<int>();
            HeartRate = parts.Value<float>();
            Temperature = parts.Value<float>();
            Conductivity = parts.Value<float>();
            ETemp = parts.Value<float>();
            BlueIOTPosX = parts.Value<float>();
            BlueIOTPosY = parts.Value<float>();
            HeartRateRange = parts.Make<FloatRange>();
            TemperatureRange = parts.Make<FloatRange>();
            ConductivityRange = parts.Make<FloatRange>();
            ETempRange = parts.Make<FloatRange>();
            BlueIOTPosXRange = parts.Make<FloatRange>();
            BlueIOTPosYRange = parts.Make<FloatRange>();
        }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[]
        {
            new ModulatorOutput<int>("Count"),
            new ModulatorOutput<float>("HeartRate"),
            new ModulatorOutput<float>("Temperature"),
            new ModulatorOutput<float>("Conductivity"),
            new ModulatorOutput<float>("ETemp"),
            new ModulatorOutput<float>("BlueIOTPosX"),
            new ModulatorOutput<float>("BlueIOTPosY"),
        };

        public GenericValue<int> Count { get; set; }
        public GenericValue<float> HeartRate { get; set; }
        public GenericValue<float> Temperature { get; set; }
        public GenericValue<float> Conductivity { get; set; }
        public GenericValue<float> ETemp { get; set; }
        public GenericValue<float> BlueIOTPosX { get; set; }
        public GenericValue<float> BlueIOTPosY { get; set; }
        public FloatRange HeartRateRange { get; set; }
        public FloatRange TemperatureRange { get; set; }
        public FloatRange ConductivityRange { get; set; }
        public FloatRange ETempRange { get; set; }
        public FloatRange BlueIOTPosXRange { get; set; }
        public FloatRange BlueIOTPosYRange { get; set; }
    }
}
