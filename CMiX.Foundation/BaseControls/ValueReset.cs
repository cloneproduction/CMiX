// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Undo;

namespace CMiX.Foundation.BaseControls;

public static class ValueReset
{
    // Resets the values as one undo step and one message.
    public static void ResetAll<T>(this TransactionManager transactions, params GenericValue<T>[] values)
    {
        using (transactions.Begin())
            foreach (var value in values)
                value.Reset();
    }
}
