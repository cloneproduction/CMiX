// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking.Messages
{
    // The messages of one action. A peer applies all of them in order.
    public record MessageTransaction(Guid ID, IReadOnlyList<IMessage> Messages) : IMessage;
}
