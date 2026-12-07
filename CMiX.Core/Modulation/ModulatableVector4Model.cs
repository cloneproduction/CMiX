// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Modulation
{
    public record ModulatableVector4Model : IControlModel
    {
        public Guid ID { get; init; } = Guid.NewGuid();
        public ModulatableValueModel<float> X { get; init; } = ModulatableValueModel<float>.Of("X", 0f);
        public ModulatableValueModel<float> Y { get; init; } = ModulatableValueModel<float>.Of("Y", 0f);
        public ModulatableValueModel<float> Z { get; init; } = ModulatableValueModel<float>.Of("Z", 0f);
        public ModulatableValueModel<float> W { get; init; } = ModulatableValueModel<float>.Of("W", 0f);

        public static ModulatableVector4Model Of(float x, float y, float z, float w) => new()
        {
            X = ModulatableValueModel<float>.Of("X", x),
            Y = ModulatableValueModel<float>.Of("Y", y),
            Z = ModulatableValueModel<float>.Of("Z", z),
            W = ModulatableValueModel<float>.Of("W", w)
        };
    }
}
