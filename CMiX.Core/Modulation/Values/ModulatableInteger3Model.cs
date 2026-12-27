// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation;

namespace CMiX.Core.Modulation;

public record ModulatableInteger3Model : IControlModel
{
    public ModulatableValueModel<int> X { get; init; } = ModulatableValueModel<int>.Of(0);
    public ModulatableValueModel<int> Y { get; init; } = ModulatableValueModel<int>.Of(0);
    public ModulatableValueModel<int> Z { get; init; } = ModulatableValueModel<int>.Of(0);

    public static ModulatableInteger3Model Of(int x, int y, int z) => new()
    {
        X = ModulatableValueModel<int>.Of(x),
        Y = ModulatableValueModel<int>.Of(y),
        Z = ModulatableValueModel<int>.Of(z)
    };
}
