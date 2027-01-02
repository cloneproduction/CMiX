// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Networking.Messages;

namespace CMiX.Foundation.Networking.Sync;

// Carries the message for the MessageSent event.
public sealed class MessageSentEventArgs : EventArgs
{
    public MessageSentEventArgs(IMessage message)
    {
        Message = message;
    }

    public IMessage Message { get; }
}
