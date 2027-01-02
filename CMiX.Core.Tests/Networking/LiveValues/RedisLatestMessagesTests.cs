// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.LiveValues;
using StackExchange.Redis;
using Xunit;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking.LiveValues;

// The outage tests start a Memurai of their own. The service on 6379 keeps running.
[Trait("Category", "Redis")]
public sealed class RedisLatestMessagesTests : IClassFixture<RedisFixture>, IDisposable
{
    private const string MemuraiPath = @"C:\Program Files\Memurai\memurai.exe";
    private const int PrivatePort = 6381;
    private const int WaitLimitMs = 10000;
    private const string SkipReason = "Redis not reachable on 127.0.0.1:6379";

    // The first subscribe fails after about 6 seconds with no server.
    private static readonly TimeSpan FirstFailure = TimeSpan.FromSeconds(8);

    private readonly RedisFixture _fixture;
    private readonly string _prefix = "cmix:test:" + Guid.NewGuid().ToString("N").Substring(0, 8);
    private readonly RedisLatestMessages _messages = new(TimeProvider.System);

    public RedisLatestMessagesTests(RedisFixture fixture) => _fixture = fixture;

    public void Dispose() => _messages.Dispose();

    // The peer name is the client name on the server, so a test can count its connections.
    private SyncOptions Options() => SyncOptions.Defaults with { PeerName = _prefix };

    private SyncOptions PrivateOptions() => Options() with { Port = PrivatePort };

    private static PrivateMemurai PrivateServer()
    {
        Skip.IfNot(File.Exists(MemuraiPath), "Memurai is not installed at " + MemuraiPath);
        Skip.If(PortIsBusy(), $"Port {PrivatePort} is busy. Stop the process that uses it.");
        return new PrivateMemurai(MemuraiPath, PrivatePort, "--save", "", "--appendonly", "no");
    }

    private static bool PortIsBusy()
    {
        try
        {
            using var client = new TcpClient();
            client.Connect("127.0.0.1", PrivatePort);
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    private static Task<ConnectionMultiplexer> ConnectToPrivateServerAsync() =>
        ConnectionMultiplexer.ConnectAsync($"127.0.0.1:{PrivatePort}");

    private string TextOf(string channel)
    {
        var message = _messages.Latest(channel);
        if (message is null)
            return null;

        return Encoding.UTF8.GetString(message.Payload);
    }

    private static Task PublishAsync(ConnectionMultiplexer publisher, string channel, string text) =>
        publisher.GetSubscriber().PublishAsync(RedisChannel.Literal(channel), Encoding.UTF8.GetBytes(text));

    private async Task PublishUntilReadAsync(ConnectionMultiplexer publisher, string channel, string text)
    {
        var watch = Stopwatch.StartNew();
        while (TextOf(channel) != text)
        {
            Assert.True(watch.ElapsedMilliseconds < WaitLimitMs, $"'{text}' did not arrive on {channel}.");
            await PublishAsync(publisher, channel, text);
            await Task.Delay(50);
        }
    }

    private async Task PublishOnPrivateServerUntilReadAsync(string channel, string text)
    {
        await using var publisher = await ConnectToPrivateServerAsync();
        await PublishUntilReadAsync(publisher, channel, text);
    }

    // One session has two connections: the commands and the subscriptions.
    private async Task WaitForOneSessionAsync(ConnectionMultiplexer server)
    {
        var watch = Stopwatch.StartNew();
        while (await CountConnectionsAsync(server) != 2)
        {
            Assert.True(watch.ElapsedMilliseconds < WaitLimitMs, "The connections of an ended session stay open.");
            await Task.Delay(50);
        }
    }

    private async Task<int> CountConnectionsAsync(ConnectionMultiplexer server)
    {
        var clients = (string)await server.GetDatabase().ExecuteAsync("CLIENT", "LIST");
        return clients.Split('\n').Count(line => line.Contains("name=" + _prefix));
    }

    // Ends a session of this age two times, then stops.
    private async Task StartTwiceMoreAtAgeAsync(TimeSpan age)
    {
        using var messages = new RedisLatestMessages(TimeProvider.System);
        messages.Start(PrivateOptions(), [_prefix + ":"]);
        await Task.Delay(age);
        messages.Start(PrivateOptions(), [_prefix + ":"]);
        await Task.Delay(age);
        messages.Start(PrivateOptions(), [_prefix + ":"]);
    }

    [SkippableFact]
    public async Task Latest_AfterTwoMessages_IsTheSecond()
    {
        Skip.IfNot(_fixture.Available, SkipReason);
        var channel = _prefix + ":a";
        var before = TimeProvider.System.GetTimestamp();
        _messages.Start(Options(), [_prefix + ":"]);
        await PublishUntilReadAsync(_fixture.Multiplexer, channel, "first");

        // Many messages, so a queue with no order also fails.
        for (var i = 0; i < 200; i++)
            await PublishAsync(_fixture.Multiplexer, channel, "between " + i);

        await PublishAsync(_fixture.Multiplexer, channel, "second");
        await PublishUntilReadAsync(_fixture.Multiplexer, _prefix + ":end", "end");

        Assert.Equal("second", TextOf(channel));
        Assert.InRange(_messages.Latest(channel).ReceivedAt, before, TimeProvider.System.GetTimestamp());
    }

    [SkippableFact]
    public async Task ReceivedMessages_AfterTwoStarts_CountsEveryMessage()
    {
        Skip.IfNot(_fixture.Available, SkipReason);
        Assert.Equal(0, _messages.ReceivedMessages);

        for (var round = 1; round <= 2; round++)
        {
            _messages.Start(Options(), [_prefix + ":"]);
            await PublishUntilReadAsync(_fixture.Multiplexer, _prefix + ":ready", "ready " + round);
            // The last ready messages can still be on their way.
            await Task.Delay(200);
            var before = _messages.ReceivedMessages;
            Assert.True(before > 100 * (round - 1));

            for (var i = 0; i < 100; i++)
                await PublishAsync(_fixture.Multiplexer, _prefix + ":a", "message " + i);

            await PublishUntilReadAsync(_fixture.Multiplexer, _prefix + ":a", "message 99");
            await Task.Delay(200);
            Assert.InRange(_messages.ReceivedMessages - before, 100, 105);
        }
    }

    [SkippableFact]
    public async Task Latest_OfAChannelWithNoMessage_IsNull()
    {
        Skip.IfNot(_fixture.Available, SkipReason);
        Assert.Null(_messages.Latest(_prefix + ":a"));

        _messages.Start(Options(), [_prefix + ":"]);
        await PublishUntilReadAsync(_fixture.Multiplexer, _prefix + ":a", "a");

        Assert.Null(_messages.Latest(_prefix + ":b"));
    }

    [SkippableFact]
    public async Task Start_WithNoServer_SubscribesWhenTheServerStarts()
    {
        using var server = PrivateServer();
        _messages.Start(PrivateOptions(), [_prefix + ":"]);
        await Task.Delay(FirstFailure);

        server.Start();

        await PublishOnPrivateServerUntilReadAsync(_prefix + ":a", "a");
    }

    [SkippableFact]
    public async Task Latest_AfterTwoServerRestarts_IsANewMessage()
    {
        using var server = PrivateServer();
        server.Start();
        _messages.Start(PrivateOptions(), [_prefix + ":"]);
        await PublishOnPrivateServerUntilReadAsync(_prefix + ":a", "before");

        for (var round = 1; round <= 2; round++)
        {
            server.Kill();
            server.Start();
            await PublishOnPrivateServerUntilReadAsync(_prefix + ":a", "restart " + round);
        }
    }

    [SkippableFact]
    public async Task Start_ASecondTime_ForgetsTheMessagesOfTheFirst()
    {
        Skip.IfNot(_fixture.Available, SkipReason);
        var channel = _prefix + ":a";
        _messages.Start(Options(), [_prefix + ":"]);
        await PublishUntilReadAsync(_fixture.Multiplexer, channel, "start 0");

        for (var round = 1; round <= 2; round++)
        {
            _messages.Start(Options(), [_prefix + ":"]);
            Assert.Null(_messages.Latest(channel));
            await PublishUntilReadAsync(_fixture.Multiplexer, channel, "start " + round);
        }

        await WaitForOneSessionAsync(_fixture.Multiplexer);
    }

    [SkippableFact]
    public async Task Start_ASecondTimeWithNoServer_EndsTheFirstTaskWithNoFault()
    {
        using var server = PrivateServer();
        var faults = new ConcurrentQueue<string>();
        void Collect(object sender, UnobservedTaskExceptionEventArgs e)
        {
            // Other tests run at the same time. Only the faults of this class count.
            var text = e.Exception.ToString();
            if (text.Contains(typeof(RedisLatestMessages).FullName))
                faults.Enqueue(text);
        }

        TaskScheduler.UnobservedTaskException += Collect;
        try
        {
            // The ages go from the start of the connect to after the first failure of the subscribe.
            var ages = Enumerable.Range(0, 16).Select(index => TimeSpan.FromMilliseconds(index * 500));
            await Task.WhenAll(ages.Select(StartTwiceMoreAtAgeAsync));
            _messages.Start(PrivateOptions(), [_prefix + ":"]);
            await Task.Delay(FirstFailure);
            GarbageCollection.Collect();

            Assert.Empty(faults);

            server.Start();
            await PublishOnPrivateServerUntilReadAsync(_prefix + ":a", "a");
            await using var observer = await ConnectToPrivateServerAsync();
            await WaitForOneSessionAsync(observer);
        }
        finally
        {
            TaskScheduler.UnobservedTaskException -= Collect;
        }
    }

    [Fact]
    public void Start_WithNoServer_ReturnsAtOnce()
    {
        var watch = Stopwatch.StartNew();

        _messages.Start(PrivateOptions(), [_prefix + ":"]);
        _messages.Start(PrivateOptions(), [_prefix + ":"]);
        _messages.Stop();

        // One connect with no server takes about 4 seconds.
        Assert.InRange(watch.ElapsedMilliseconds, 0, 1000);
    }

    [SkippableFact]
    public async Task Stop_ThenStart_ReadsAgain()
    {
        Skip.IfNot(_fixture.Available, SkipReason);
        var channel = _prefix + ":a";

        for (var round = 1; round <= 2; round++)
        {
            _messages.Start(Options(), [_prefix + ":"]);
            await PublishUntilReadAsync(_fixture.Multiplexer, channel, "round " + round);
            _messages.Stop();
            Assert.Null(_messages.Latest(channel));
        }
    }

    [Fact]
    public void Stop_BeforeTheFirstStart_DoesNothing()
    {
        _messages.Stop();

        Assert.Null(_messages.Latest(_prefix + ":a"));
    }

    // The second prefix has no colon at its end, as the channel of the beat.
    [SkippableFact]
    public async Task Start_WithTwoPrefixes_ReadsBothOnOneConnection()
    {
        Skip.IfNot(_fixture.Available, SkipReason);
        var outputs = _prefix + ":outputs:";
        var beat = _prefix + ":beat";
        var other = _prefix + ":wake";

        for (var round = 1; round <= 2; round++)
        {
            _messages.Start(Options(), [outputs, beat]);
            await PublishUntilReadAsync(_fixture.Multiplexer, beat, "beat " + round);
            await PublishAsync(_fixture.Multiplexer, other, "other");
            await PublishUntilReadAsync(_fixture.Multiplexer, beat + "s", "longer name");
            await PublishUntilReadAsync(_fixture.Multiplexer, outputs + "a", "output " + round);

            Assert.Equal("beat " + round, TextOf(beat));
            Assert.Null(_messages.Latest(other));
            await WaitForOneSessionAsync(_fixture.Multiplexer);
        }
    }

    // The server refuses one prefix: the second one, then the first one.
    [SkippableFact]
    public async Task Start_WithOnePrefixRefused_ReadsTheOtherAndThenBoth()
    {
        using var server = PrivateServer();
        server.Start();
        var first = _prefix + ":first";
        var second = _prefix + ":second";
        await using var admin = await ConnectToPrivateServerAsync();

        foreach (var (allowed, refused) in new[] { (first, second), (second, first) })
        {
            await SetChannelsAsync(admin, "resetchannels", $"&{allowed}*");
            _messages.Start(PrivateOptions(), [first, second]);
            await PublishUntilReadAsync(admin, allowed, "allowed");
            // Longer than one retry.
            await Task.Delay(TimeSpan.FromSeconds(2));
            Assert.Equal(1, (int)await admin.GetDatabase().ExecuteAsync("PUBSUB", "NUMPAT"));

            await SetChannelsAsync(admin, "allchannels");
            await PublishUntilReadAsync(admin, refused, "no longer refused");
            await PublishUntilReadAsync(admin, allowed, "still allowed");
            Assert.Equal(2, (int)await admin.GetDatabase().ExecuteAsync("PUBSUB", "NUMPAT"));
        }
    }

    private static Task SetChannelsAsync(ConnectionMultiplexer admin, params string[] rules) =>
        admin.GetDatabase().ExecuteAsync("ACL", ["SETUSER", "default", .. rules]);

    [SkippableFact]
    public async Task Start_WithAPatternCharacterInThePrefix_ReadsOnlyThisPrefix()
    {
        Skip.IfNot(_fixture.Available, SkipReason);
        var channelPrefix = _prefix + @"[ab]*?\:";
        string[] others = [_prefix + @"a12\:x", _prefix + "a12:x", _prefix + @"[ab]12\:x"];
        _messages.Start(Options(), [channelPrefix]);
        await PublishUntilReadAsync(_fixture.Multiplexer, channelPrefix + "x", "first");

        foreach (var other in others)
            await PublishAsync(_fixture.Multiplexer, other, "other");

        await PublishUntilReadAsync(_fixture.Multiplexer, channelPrefix + "x", "second");

        Assert.All(others, other => Assert.Null(_messages.Latest(other)));
    }
}
