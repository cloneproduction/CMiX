// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.LiveValues;

namespace CMiX.Core.Tests.Support;

// The test sets the messages. The fake records each start and counts the reads.
public sealed class FakeLatestMessages : ILatestMessages
{
    private readonly Dictionary<string, LatestMessage> _messages = [];

    public List<SyncOptions> StartedOptions { get; } = [];

    public List<IReadOnlyList<string>> StartedPrefixes { get; } = [];

    public int ReadCount { get; private set; }

    public long ReceivedMessages { get; set; }

    public void Set(string channel, LatestMessage message) => _messages[channel] = message;

    public void Start(SyncOptions options, IReadOnlyList<string> channelPrefixes)
    {
        _messages.Clear();
        StartedOptions.Add(options);
        StartedPrefixes.Add(channelPrefixes);
    }

    public void Stop() => _messages.Clear();

    public void Dispose() => Stop();

    public LatestMessage Latest(string channel)
    {
        ReadCount++;
        return _messages.GetValueOrDefault(channel);
    }
}
