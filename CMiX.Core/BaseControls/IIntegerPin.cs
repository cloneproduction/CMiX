// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.BaseControls
{
    // A member of a filter that the shader takes as an int: an enum or a whole number.
    public interface IIntegerPin
    {
        string Label { get; }
        int Value { get; }
        IControl Source { get; }
    }
}
