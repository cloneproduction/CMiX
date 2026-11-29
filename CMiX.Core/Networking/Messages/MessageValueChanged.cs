// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking.Messages
{
    public record MessageValueChanged(Guid ID, IControlModel Value) : IMessage
    {
        public MessageValueChanged() : this(Guid.NewGuid(), default!) { }
    }
}
