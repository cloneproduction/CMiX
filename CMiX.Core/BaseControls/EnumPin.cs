// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.BaseControls
{
    // An enum of a filter as the int of its shader pin.
    public sealed class EnumPin<T> : IIntegerPin where T : struct, Enum
    {
        private readonly GenericValue<T> value;

        public EnumPin(GenericValue<T> value)
        {
            this.value = value;
        }

        public string Label => value.Label;
        public int Value => Convert.ToInt32(value.Value);
        public IControl Source => value;
    }
}
