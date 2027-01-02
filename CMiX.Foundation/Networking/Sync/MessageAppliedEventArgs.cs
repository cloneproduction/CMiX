// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync.Store;

namespace CMiX.Foundation.Networking.Sync;

// Carries a stream entry and its message for the MessageApplied event.
public sealed class MessageAppliedEventArgs : EventArgs
{
    public MessageAppliedEventArgs(StreamEntry entry, IMessage message)
    {
        Entry = entry;
        Message = message;
    }

    public StreamEntry Entry { get; }
    public IMessage Message { get; }
}
