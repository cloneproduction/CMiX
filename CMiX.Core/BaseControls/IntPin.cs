// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.BaseControls
{
    // A whole number of a filter as the int of its shader pin.
    public sealed class IntPin : IIntegerPin
    {
        private readonly GenericValue<int> value;

        public IntPin(string label, GenericValue<int> value)
        {
            Label = label;
            this.value = value;
        }

        public string Label { get; }
        public int Value => value.Value;
        public IControl Source => value;
    }
}
