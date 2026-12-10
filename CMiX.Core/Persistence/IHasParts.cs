// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Persistence
{
    // A control with parts that have another name in its model, so ModelMapper does not find them.
    public interface IHasParts
    {
        IEnumerable<ControlPart> Parts { get; }
    }
}
