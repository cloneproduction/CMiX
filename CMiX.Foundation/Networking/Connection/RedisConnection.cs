// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using StackExchange.Redis;

namespace CMiX.Foundation.Networking.Connection;

// The connection of the Redis store: connect, reconnect, the wake channel and dispose.
internal sealed class RedisConnection : IAsyncDisposable
{
    // The wait between two tries to connect grows from the first value to the second.
    private static readonly TimeSpan MinRetryWait = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan MaxRetryWait = TimeSpan.FromSeconds(10);

    // The client starts a new try at a heartbeat.
    private static readonly TimeSpan Heartbeat = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(3);

    public static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(2);

    public static readonly TimeSpan ReconnectTime = MaxRetryWait + Heartbeat + ConnectTimeout;

    private readonly SyncOptions _options;
    private readonly ConfigurationOptions _configuration;
    private readonly RedisChannel _wakeChannel;
    private readonly Action _woken;
    private readonly Action _changed;

    private ConnectionMultiplexer _multiplexer;
    private ISubscriber _subscriber;
    private volatile string _lastError = string.Empty;
    private int _subscribing;

    public RedisConnection(SyncOptions options, RedisChannel wakeChannel, Action woken, Action changed)
    {
        _options = options;
        _configuration = ConfigurationOf(options);
        _wakeChannel = wakeChannel;
        _woken = woken;
        _changed = changed;
    }

    public bool IsConnected => _multiplexer is not null && _multiplexer.IsConnected;

    public string LastError => _lastError;

    internal static ConfigurationOptions ConfigurationOf(SyncOptions options)
    {
        var configuration = new ConfigurationOptions
        {
            AbortOnConnectFail = false,
            ConnectTimeout = MillisecondsOf(ConnectTimeout),
            ConnectRetry = 3,
            SyncTimeout = MillisecondsOf(CommandTimeout),
            HeartbeatInterval = Heartbeat,
            DefaultDatabase = options.Database,
            User = options.User,
            ReconnectRetryPolicy = new ExponentialRetry(MillisecondsOf(MinRetryWait), MillisecondsOf(MaxRetryWait))
        };
        configuration.EndPoints.Add(options.Ip, options.Port);

        if (!string.IsNullOrEmpty(options.Password))
            configuration.Password = options.Password;

        if (!string.IsNullOrEmpty(options.PeerName))
            configuration.ClientName = options.PeerName;

        return configuration;
    }

    private static int MillisecondsOf(TimeSpan time) => (int)time.TotalMilliseconds;

    public async Task ConnectAsync(CancellationToken ct)
    {
        if (_multiplexer is not null)
        {
            await EnsureSubscribedAsync().ConfigureAwait(false);
            return;
        }

        // Connects on a background task without the token, so a cancel never drops a multiplexer that nobody closes.
        var multiplexer = await Task.Run(async () =>
        {
            try
            {
                return await ConnectionMultiplexer.ConnectAsync(_configuration).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _lastError = ex.Message;
                return null;
            }
        }).ConfigureAwait(false);

        if (multiplexer is null)
            return;

        // A cancel while the connect ran. The multiplexer is not stored, so it is closed here.
        if (ct.IsCancellationRequested)
        {
            await CloseAndDisposeAsync(multiplexer).ConfigureAwait(false);
            return;
        }

        multiplexer.ConnectionFailed += OnConnectionFailed;
        multiplexer.ConnectionRestored += OnConnectionRestored;
        _multiplexer = multiplexer;

        // The handler was not attached while the first connect ran. Without this the user sees
        // no reason until the multiplexer tries again.
        if (!multiplexer.IsConnected && _lastError.Length == 0)
            _lastError = "No connection to " + _options.Ip + ":" + _options.Port + ".";

        await EnsureSubscribedAsync().ConfigureAwait(false);

        _changed();
    }

    private void OnConnectionFailed(object sender, ConnectionFailedEventArgs e)
    {
        _lastError = Describe(e);
        _changed();
    }

    private void OnConnectionRestored(object sender, ConnectionFailedEventArgs e)
    {
        _lastError = string.Empty;

        // The first subscribe fails when the server is down at that moment. Then the readers
        // poll until this one gets through.
        _ = Task.Run(EnsureSubscribedAsync);

        _changed();
    }

    private static string Describe(ConnectionFailedEventArgs e)
    {
        var message = e.Exception?.Message;
        return string.IsNullOrEmpty(message) ? e.FailureType.ToString() : e.FailureType + ": " + message;
    }

    // The wake channel is an optimization. Without it the readers fall back to polling.
    private async Task EnsureSubscribedAsync()
    {
        var multiplexer = _multiplexer;
        if (multiplexer is null || _subscriber is not null)
            return;

        if (Interlocked.CompareExchange(ref _subscribing, 1, 0) != 0)
            return;

        try
        {
            if (_subscriber is null)
            {
                var subscriber = multiplexer.GetSubscriber();
                await subscriber.SubscribeAsync(_wakeChannel, OnWake).ConfigureAwait(false);
                _subscriber = subscriber;
            }
        }
        catch (Exception)
        {
        }
        finally
        {
            Volatile.Write(ref _subscribing, 0);
        }
    }

    private void OnWake(RedisChannel channel, RedisValue message) => _woken();

    public IDatabase Database()
    {
        if (_multiplexer is null)
            throw new InvalidOperationException("The Redis store is not connected. Call ConnectAsync first.");

        // No database argument, so DefaultDatabase from the configuration applies.
        return _multiplexer.GetDatabase();
    }

    public IServer Server()
    {
        if (_multiplexer is null)
            throw new InvalidOperationException("The Redis store is not connected. Call ConnectAsync first.");

        var endPoints = _multiplexer.GetEndPoints();
        if (endPoints.Length == 0)
            throw new InvalidOperationException("The Redis store has no endpoint.");

        foreach (var endPoint in endPoints)
        {
            var candidate = _multiplexer.GetServer(endPoint);
            if (candidate.IsConnected)
                return candidate;
        }

        return _multiplexer.GetServer(endPoints[0]);
    }

    public async ValueTask DisposeAsync()
    {
        var multiplexer = _multiplexer;
        _multiplexer = null;
        if (multiplexer is null)
            return;

        multiplexer.ConnectionFailed -= OnConnectionFailed;
        multiplexer.ConnectionRestored -= OnConnectionRestored;

        await CloseAndDisposeAsync(multiplexer).ConfigureAwait(false);
    }

    private async Task CloseAndDisposeAsync(ConnectionMultiplexer multiplexer)
    {
        // Bounded, so a dead server cannot hold up shutdown.
        try
        {
            await Task.WhenAny(CloseAsync(multiplexer), Task.Delay(TimeSpan.FromSeconds(2))).ConfigureAwait(false);
        }
        catch (Exception)
        {
        }

        try
        {
            multiplexer.Dispose();
        }
        catch (Exception)
        {
        }
    }

    private async Task CloseAsync(ConnectionMultiplexer multiplexer)
    {
        var subscriber = _subscriber;
        _subscriber = null;

        try
        {
            if (subscriber is not null)
                await subscriber.UnsubscribeAsync(_wakeChannel, OnWake).ConfigureAwait(false);
        }
        catch (Exception)
        {
        }

        try
        {
            await multiplexer.CloseAsync().ConfigureAwait(false);
        }
        catch (Exception)
        {
        }
    }
}
