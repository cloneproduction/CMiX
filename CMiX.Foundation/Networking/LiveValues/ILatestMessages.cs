// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Foundation.Networking.LiveValues;

// The newest message of each channel that starts with one of the prefixes. No history and no guarantee of delivery.
public interface ILatestMessages : IDisposable
{
    // Returns at once. It leaves the earlier server and forgets its messages.
    void Start(SyncOptions options, IReadOnlyList<string> channelPrefixes);

    // Returns at once. It leaves the server and forgets the messages. It does nothing before the first Start.
    void Stop();

    // Null when no message came on the channel since the start.
    LatestMessage Latest(string channel);

    // The count of all the messages that came. A new start does not reset it.
    long ReceivedMessages { get; }
}
