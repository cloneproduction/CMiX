// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.LiveValues;
using Xunit;

namespace CMiX.Core.Tests.Networking.LiveValues;

// The peer runs on a store in memory, and the messages are a fake. No Redis is used.
public sealed class EngineMessagesTests : IAsyncLifetime
{
    private const string Prefix = "cmix:test:engine";
    private const string OtherPrefix = "cmix:test:other";
    private const string Name = "beat";

    private readonly FakeTimeProvider _time = new();
    private readonly FakeLatestMessages _messages = new();
    private readonly SyncPeer _peer = SyncWaits.CreatePeer(new RecordingSyncTarget(), new InMemorySyncStore());
    private readonly EngineMessages _engineMessages;

    public EngineMessagesTests()
    {
        _engineMessages = new EngineMessages(_messages, _time);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        _peer.Stop();
        await _peer.Stopped;
    }

    [Fact]
    public void Attach_TwoChangesOfTheOptions_StartsTheMessagesTwice()
    {
        _engineMessages.Attach(_peer);
        Assert.Empty(_messages.StartedOptions);

        foreach (var prefix in new[] { Prefix, OtherPrefix })
        {
            _peer.Start(OptionsOf(prefix));
            Assert.Same(_peer.Options, _messages.StartedOptions[^1]);
            Assert.Equal([$"{prefix}:modulators:ModulatorOutput:", $"{prefix}:engine:"], _messages.StartedPrefixes[^1]);
            Assert.Null(_engineMessages.Fresh(Name));

            var message = Receive(prefix);
            Assert.Same(message, _engineMessages.Fresh(Name));
        }

        Assert.Equal([Prefix, OtherPrefix], _messages.StartedOptions.Select(options => options.KeyPrefix));
    }

    [Fact]
    public void Attach_ToAPeerThatStarted_StartsTheMessagesOnce()
    {
        _peer.Start(OptionsOf(Prefix));

        _engineMessages.Attach(_peer);

        Assert.Same(_peer.Options, Assert.Single(_messages.StartedOptions));
        var message = Receive(Prefix);
        Assert.Same(message, _engineMessages.Fresh(Name));
    }

    [Fact]
    public void Attach_Twice_StartsTheMessagesOnceForEachChange()
    {
        _engineMessages.Attach(_peer);
        _engineMessages.Attach(_peer);

        foreach (var prefix in new[] { Prefix, OtherPrefix })
            _peer.Start(OptionsOf(prefix));

        Assert.Equal([Prefix, OtherPrefix], _messages.StartedOptions.Select(options => options.KeyPrefix));
    }

    [Fact]
    public void Fresh_BeforeAttach_IsNull()
    {
        _peer.Start(OptionsOf(Prefix));
        Receive(Prefix);

        Assert.Null(_engineMessages.Fresh(Name));
        Assert.Equal(0, _messages.ReadCount);
    }

    [Fact]
    public void Fresh_AMessageOlderThanHalfASecond_IsNull()
    {
        AttachAndStart();

        for (var round = 1; round <= 2; round++)
        {
            var message = Receive(Prefix);
            _time.Now += _time.TimestampFrequency / 2;
            Assert.Same(message, _engineMessages.Fresh(Name));

            _time.Now++;
            Assert.Null(_engineMessages.Fresh(Name));
        }
    }

    [Fact]
    public void Fresh_BeforeTheOptions_IsNull()
    {
        _engineMessages.Attach(_peer);
        Receive(Prefix);

        Assert.Null(_engineMessages.Fresh(Name));
        Assert.Equal(0, _messages.ReadCount);
    }

    [Fact]
    public void Fresh_AChannelWithALongerName_IsNull()
    {
        AttachAndStart();

        _messages.Set($"{Prefix}:beats", new LatestMessage([1], _time.Now));

        Assert.Null(_engineMessages.Fresh(Name));
    }

    [Fact]
    public void AgeOf_BeforeAttach_IsNull()
    {
        _peer.Start(OptionsOf(Prefix));
        Receive(Prefix);

        Assert.Null(_engineMessages.AgeOf(Name));
    }

    [Fact]
    public void AgeOf_AMessageThatGetsOld_GrowsUntilTheNextMessage()
    {
        AttachAndStart();
        Assert.Null(_engineMessages.AgeOf(Name));

        for (var round = 1; round <= 2; round++)
        {
            Receive(Prefix);
            Assert.Equal(TimeSpan.Zero, _engineMessages.AgeOf(Name));

            _time.Now += 10 * _time.TimestampFrequency;
            Assert.Equal(TimeSpan.FromSeconds(10), _engineMessages.AgeOf(Name));
        }
    }

    [Fact]
    public void AgeOf_AfterANewStart_IsNull()
    {
        _engineMessages.Attach(_peer);

        for (var database = 1; database <= 2; database++)
        {
            _peer.Start(OptionsOf(Prefix) with { Database = database });
            Assert.Null(_engineMessages.AgeOf(Name));

            Receive(Prefix);
            Assert.NotNull(_engineMessages.AgeOf(Name));
        }
    }

    private void AttachAndStart()
    {
        _engineMessages.Attach(_peer);
        _peer.Start(OptionsOf(Prefix));
    }

    private LatestMessage Receive(string prefix)
    {
        var message = new LatestMessage([1], _time.Now);
        _messages.Set($"{prefix}:{Name}", message);
        return message;
    }

    private static SyncOptions OptionsOf(string prefix) => SyncWaits.Options("A") with { KeyPrefix = prefix };
}
