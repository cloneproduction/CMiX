// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.LiveValues;
using Microsoft.Extensions.DependencyInjection;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Core.Tests.Tempo;

// The peer runs on a store in memory, and the messages are a fake. No Redis is used.
public sealed class MasterBeatReaderTests : IAsyncLifetime
{
    private const string Prefix = "cmix:test:beats";
    private const float Period = 500f;

    private readonly FakeTimeProvider _time = new();
    private readonly FakeLatestMessages _messages = new();
    private readonly SyncPeer _peer = SyncWaits.CreatePeer(new RecordingSyncTarget(), new InMemorySyncStore());
    private readonly MasterBeat _masterBeat = TestServiceProviderFactory.Create().GetRequiredService<MasterBeat>();
    private readonly MasterBeatReader _reader;

    public MasterBeatReaderTests()
    {
        _masterBeat.Period.Value = Period;
        var engineMessages = new EngineMessages(_messages, _time);
        engineMessages.Attach(_peer);
        _peer.Start(SyncWaits.Options("A") with { KeyPrefix = Prefix });
        _reader = new MasterBeatReader(new EngineMessageReader(engineMessages, _time), _masterBeat);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        _peer.Stop();
        await _peer.Stopped;
    }

    [Fact]
    public void Beats_AFreshMessage_AddsItsAge()
    {
        Receive(1260.25);
        Assert.Equal(1260.25, _reader.Beats());

        Wait(250);
        Assert.Equal(1260.75, _reader.Beats());

        Wait(125);
        Assert.Equal(1261, _reader.Beats());
    }

    [Fact]
    public void Beats_InPause_AddsNoAge()
    {
        Receive(1260.25);
        Wait(250);

        for (var round = 1; round <= 2; round++)
        {
            _masterBeat.Pause.Value = true;
            Assert.Equal(1260.25, _reader.Beats());

            _masterBeat.Pause.Value = false;
            Assert.Equal(1260.75, _reader.Beats());
        }
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-500f)]
    [InlineData(float.NaN)]
    public void Beats_APeriodThatIsNotPositive_AddsNoAge(float period)
    {
        Receive(1260.25);
        Wait(250);

        for (var round = 1; round <= 2; round++)
        {
            _masterBeat.Period.Value = period;
            Assert.Equal(1260.25, _reader.Beats());

            _masterBeat.Period.Value = Period;
            Assert.Equal(1260.75, _reader.Beats());
        }
    }

    [Fact]
    public void Beats_AfterTheMessagesStopAndComeBack_IsNullThenTheBeats()
    {
        Assert.Null(_reader.Beats());

        foreach (var beats in new[] { 4.5, 1260.25 })
        {
            Receive(beats);
            Assert.Equal(beats, _reader.Beats());

            Wait(501);
            Assert.Null(_reader.Beats());
        }
    }

    [Fact]
    public void Beats_AMessageOfAnotherFormat_IsNull()
    {
        foreach (var beats in new[] { 4.5, 1260.25 })
        {
            Receive(MessagePackSerialization.Serialize("text"));
            Assert.Null(_reader.Beats());

            Receive([]);
            Assert.Null(_reader.Beats());

            Receive(beats);
            Assert.Equal(beats, _reader.Beats());
        }
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(-0.5)]
    public void Beats_NotFiniteOrNegative_IsNull(double bad)
    {
        foreach (var beats in new[] { 0, 1260.25 })
        {
            Receive(bad);
            Assert.Null(_reader.Beats());

            Receive(beats);
            Assert.Equal(beats, _reader.Beats());
        }
    }

    [Fact]
    public void Beats_AFloat32Message_IsTheBeats()
    {
        foreach (var beats in new[] { 4.5f, 1260.25f })
        {
            Receive(MessagePackSerialization.Serialize(beats));
            Assert.Equal(beats, _reader.Beats());
        }
    }

    [Fact]
    public void IsLost_BeforeTheFirstBeat_IsFalse()
    {
        Assert.False(_reader.IsLost());

        Wait(10_000);
        Assert.False(_reader.IsLost());
    }

    [Fact]
    public void IsLost_WhileTheBeatsCome_IsFalse()
    {
        for (var frame = 1; frame <= 200; frame++)
        {
            Receive(frame);
            Assert.False(_reader.IsLost());
            Wait(16);
            Assert.False(_reader.IsLost());
        }
    }

    [Fact]
    public void IsLost_AStopShorterThanOneSecond_IsFalse()
    {
        foreach (var beats in new[] { 4.5, 1260.25 })
        {
            Receive(beats);
            Wait(999);
            Assert.False(_reader.IsLost());
        }
    }

    [Fact]
    public void IsLost_AStopOfOneSecondOrMore_IsTrue()
    {
        foreach (var beats in new[] { 4.5, 1260.25 })
        {
            Receive(beats);
            Assert.False(_reader.IsLost());

            Wait(1000);
            Assert.True(_reader.IsLost());

            Wait(60_000);
            Assert.True(_reader.IsLost());
        }
    }

    [Fact]
    public void IsLost_AfterTheBeatComesBack_IsFalse()
    {
        Receive(4.5);

        foreach (var beats in new[] { 8.5, 1260.25 })
        {
            Wait(1000);
            Assert.True(_reader.IsLost());

            Receive(beats);
            Assert.False(_reader.IsLost());
        }
    }

    [Fact]
    public void IsLost_AfterAStartOnAnotherRedis_IsFalse()
    {
        for (var database = 1; database <= 2; database++)
        {
            Receive(4.5);
            Wait(1000);
            Assert.True(_reader.IsLost());

            _peer.Start(SyncWaits.Options("A") with { KeyPrefix = Prefix, Database = database });
            Assert.False(_reader.IsLost());

            Wait(1000);
            Assert.False(_reader.IsLost());
        }
    }

    [Fact]
    public void IsLost_WhileBadNumbersCome_IsFalse()
    {
        foreach (var bad in new[] { double.NaN, -0.5 })
        {
            for (var frame = 1; frame <= 4; frame++)
            {
                Receive(bad);
                Wait(500);
                Assert.Null(_reader.Beats());
                Assert.False(_reader.IsLost());
            }

            Wait(500);
            Assert.True(_reader.IsLost());
        }
    }

    private void Wait(int milliseconds) => _time.Now += milliseconds * _time.TimestampFrequency / 1000;

    private void Receive(double beats) => Receive(PayloadOf(beats));

    private void Receive(byte[] payload) => _messages.Set($"{Prefix}:engine:beat", new LatestMessage(payload, _time.Now));

    private static byte[] PayloadOf(double beats) => MessagePackSerialization.Serialize(beats).ToArray();
}
