// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;

namespace CMiX.Core.Modulation.Modulators
{
    public record VisitorDataModulatorModel : IPrefabModel, IModulatorModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public GenericValueModel<int> Count { get; set; } = new(0);
        public GenericValueModel<float> HeartRate { get; set; } = new(0);
        public GenericValueModel<float> Temperature { get; set; } = new(0f);
        public GenericValueModel<float> Conductivity { get; set; } = new(0f);
        public GenericValueModel<float> ETemp { get; set; } = new(0f);
        public GenericValueModel<float> BlueIOTPosX { get; set; } = new(0f);
        public GenericValueModel<float> BlueIOTPosY { get; set; } = new(0f);
        public FloatRangeModel HeartRateRange { get; set; } = new(0f, 1f);
        public FloatRangeModel TemperatureRange { get; set; } = new(0f, 1f);
        public FloatRangeModel ConductivityRange { get; set; } = new(0f, 1f);
        public FloatRangeModel ETempRange { get; set; } = new(0f, 1f);
        public FloatRangeModel BlueIOTPosXRange { get; set; } = new(-1f, 1f);
        public FloatRangeModel BlueIOTPosYRange { get; set; } = new(1f, -1f);
    }
}
