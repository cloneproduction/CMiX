// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation;

// Makes the modulation parts of one control.
public static class PartFactoryModulation
{
    public static ModulatableValue<T> Modulatable<T>(this PartFactory parts) => parts.Make<ModulatableValue<T>>();

    public static ModulatorHost MakeModulators(this PartFactory parts) => parts.Make<ModulatorHost>();
}
