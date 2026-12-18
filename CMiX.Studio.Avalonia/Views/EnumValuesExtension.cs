// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;

namespace CMiX.Studio.Avalonia.Views
{
    // Gives every value of an enum to a list: {Views:EnumValues {x:Type P:T}}.
    public class EnumValuesExtension
    {
        private readonly Type enumType;

        public EnumValuesExtension(Type enumType)
        {
            this.enumType = enumType;
        }

        public Array ProvideValue() => Enum.GetValues(enumType);
    }
}
