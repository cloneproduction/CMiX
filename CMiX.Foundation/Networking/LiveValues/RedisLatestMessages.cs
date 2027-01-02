// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using StackExchange.Redis;
using CMiX.Foundation.Networking.Connection;

namespace CMiX.Foundation.Networking.LiveValues;

// Listens to the Redis channels of a list of prefixes on one connection of its own.
public sealed class RedisLatestMessages : ILatestMessages
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(2);

    private readonly TimeProvider _time;
    private Session _session;
    private long _receivedMessages;

    public RedisLatestMessages(TimeProvider time)
    {
        _time = time;
    }

    public void Start(SyncOptions options, IReadOnlyList<string> channelPrefixes)
    {
        var session = new Session(options.WithFallbacks(), channelPrefixes.Select(PatternOf).ToArray(), _time, CountMessage);
        Replace(session);
        session.Start();
    }

    public void Stop() => Replace(null);

    public void Dispose() => Stop();

    public LatestMessage Latest(string channel) => Volatile.Read(ref _session)?.Latest(channel);

    public long ReceivedMessages => Interlocked.Read(ref _receivedMessages);

    private void CountMessage() => Interlocked.Increment(ref _receivedMessages);

    private void Replace(Session session) => Interlocked.Exchange(ref _session, session)?.End();

    private static RedisChannel PatternOf(string channelPrefix)
    {
        var escaped = channelPrefix
            .Replace("\\", "\\\\")
            .Replace("*", "\\*")
            .Replace("?", "\\?")
            .Replace("[", "\\[")
            .Replace("]", "\\]");
        return RedisChannel.Pattern(escaped + "*");
    }

    // One start. Its task is the only owner of the multiplexer, so a late connect is also closed.
    private sealed class Session
    {
        private readonly SyncOptions _options;
        private readonly RedisChannel[] _patterns;
        private readonly TimeProvider _time;
        private readonly Action _countMessage;
        private readonly CancellationTokenSource _cts = new();
        private readonly ConcurrentDictionary<string, LatestMessage> _messages = new();

        public Session(SyncOptions options, RedisChannel[] patterns, TimeProvider time, Action countMessage)
        {
            _options = options;
            _patterns = patterns;
            _time = time;
            _countMessage = countMessage;
        }

        public void Start() => _ = Task.Run(ListenAsync);

        // Cancel runs the continuations on the thread of the caller. CancelAsync does not.
        public void End() => _ = _cts.CancelAsync();

        public LatestMessage Latest(string channel) => _messages.GetValueOrDefault(channel);

        private async Task ListenAsync()
        {
            var multiplexer = await ConnectAsync().ConfigureAwait(false);
            if (multiplexer is null)
                return;

            await Task.WhenAll(_patterns.Select(pattern => SubscribeAsync(multiplexer, pattern))).ConfigureAwait(false);
            await WaitAsync(Timeout.InfiniteTimeSpan).ConfigureAwait(false);
            await CloseAndDisposeAsync(multiplexer).ConfigureAwait(false);
        }

        // Null when the session ended before a connect worked.
        private async Task<ConnectionMultiplexer> ConnectAsync()
        {
            while (!_cts.IsCancellationRequested)
            {
                try
                {
                    return await ConnectionMultiplexer.ConnectAsync(RedisConnection.ConfigurationOf(_options)).ConfigureAwait(false);
                }
                catch (Exception)
                {
                    await WaitAsync(RetryDelay).ConfigureAwait(false);
                }
            }

            return null;
        }

        // Each pattern tries on its own, so a pattern that the server refuses does not stop the others.
        // A subscribe fails while no server answers, and the Redis client does not try it again.
        // Every exception ends here: CrashSave makes a crash copy of the project for a task that fails alone.
        private async Task SubscribeAsync(ConnectionMultiplexer multiplexer, RedisChannel pattern)
        {
            while (!_cts.IsCancellationRequested)
            {
                try
                {
                    var queue = await multiplexer.GetSubscriber().SubscribeAsync(pattern).ConfigureAwait(false);
                    queue.OnMessage(Keep);
                    return;
                }
                catch (Exception)
                {
                    await ForgetSubscribeAsync(multiplexer, pattern).ConfigureAwait(false);
                    await WaitAsync(RetryDelay).ConfigureAwait(false);
                }
            }
        }

        // The Redis client keeps the queue of a failed subscribe. Nobody reads that queue, so it would grow without end.
        private async Task ForgetSubscribeAsync(ConnectionMultiplexer multiplexer, RedisChannel pattern)
        {
            try
            {
                await multiplexer.GetSubscriber().UnsubscribeAsync(pattern, flags: CommandFlags.FireAndForget).ConfigureAwait(false);
            }
            catch (Exception)
            {
            }
        }

        private void Keep(ChannelMessage message)
        {
            _messages[message.Channel.ToString()] = new LatestMessage(message.Message, _time.GetTimestamp());
            _countMessage();
        }

        // Ends early, with no exception, when the session ends.
        private async Task WaitAsync(TimeSpan delay) =>
            await Task.Delay(delay, _cts.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        // Bounded, so a dead server does not hold the connection.
        private static async Task CloseAndDisposeAsync(ConnectionMultiplexer multiplexer)
        {
            await Task.WhenAny(CloseAsync(multiplexer), Task.Delay(CloseTimeout)).ConfigureAwait(false);

            try
            {
                multiplexer.Dispose();
            }
            catch (Exception)
            {
            }
        }

        private static async Task CloseAsync(ConnectionMultiplexer multiplexer)
        {
            try
            {
                await multiplexer.CloseAsync().ConfigureAwait(false);
            }
            catch (Exception)
            {
            }
        }
    }
}
