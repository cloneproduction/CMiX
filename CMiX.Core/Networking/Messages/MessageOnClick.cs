// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking.Messages
{
    // The button sends a MessageValueChanged now. The sync tests use this one as the smallest message with an id.
    public record MessageOnClick(Guid ID) : IMessage;
}
