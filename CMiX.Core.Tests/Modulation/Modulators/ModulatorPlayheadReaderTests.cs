// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.LiveValues;
using VL.Lib.Collections;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Core.Tests.Modulation.Modulators;

// The peer runs on a store in memory, and the messages are a fake. No Redis is used.
public sealed class ModulatorPlayheadReaderTests : IAsyncLifetime
{
    private const string Prefix = "cmix:test:playheads";
    private static readonly Guid ModulatorID = Guid.Parse("0A1B2C3D-4E5F-6071-8293-A4B5C6D7E8F9");
    private static readonly string Channel = $"{Prefix}:engine:playhead:{ModulatorID}";
    private static readonly string OutputChannel = $"{Prefix}:modulators:ModulatorOutput:{ModulatorID}:Playhead";

    private readonly FakeTimeProvider _time = new();
    private readonly FakeLatestMessages _messages = new();
    private readonly SyncPeer _peer = SyncWaits.CreatePeer(new RecordingSyncTarget(), new InMemorySyncStore());
    private readonly ModulatorPlayheadReader _reader;

    public ModulatorPlayheadReaderTests()
    {
        var engineMessages = new EngineMessages(_messages, _time);
        engineMessages.Attach(_peer);
        _peer.Start(SyncWaits.Options("A") with { KeyPrefix = Prefix });
        _reader = new ModulatorPlayheadReader(new EngineMessageReader(engineMessages, _time));
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        _peer.Stop();
        await _peer.Stopped;
    }

    [Fact]
    public void PlayheadOf_AFreshMessage_IsItsPhaseItsCycleAndItsAge()
    {
        Receive(PayloadOf(0.25, 3));

        Assert.Equal(new ModulatorPlayhead(0.25, 3, 0), _reader.PlayheadOf(ModulatorID));

        _time.Now += _time.TimestampFrequency / 10;

        Assert.Equal(new ModulatorPlayhead(0.25, 3, 100), _reader.PlayheadOf(ModulatorID));
    }

    [Theory]
    [InlineData(16_777_217)]
    [InlineData(2_000_000_001)]
    public void PlayheadOf_ManyLoops_IsTheExactCycle(int cycle)
    {
        Receive(PayloadOf(0.25, cycle));

        Assert.Equal(cycle, _reader.PlayheadOf(ModulatorID).Cycle);
    }

    [Fact]
    public void PlayheadOf_AListWithAThirdNumber_IsThePlayhead()
    {
        Receive(PayloadOf(0.25, 3, 1));

        Assert.Equal(new ModulatorPlayhead(0.25, 3, 0), _reader.PlayheadOf(ModulatorID));
    }

    [Theory]
    [InlineData(new double[0])]
    [InlineData(new[] { 0.25 })]
    [InlineData(new[] { -0.01, 3 })]
    [InlineData(new[] { 1.01, 3 })]
    [InlineData(new[] { double.NaN, 3 })]
    [InlineData(new[] { double.PositiveInfinity, 3 })]
    [InlineData(new[] { 0.25, -1 })]
    [InlineData(new[] { 0.25, int.MaxValue })]
    [InlineData(new[] { 0.25, double.NaN })]
    [InlineData(new[] { 0.25, double.PositiveInfinity })]
    public void PlayheadOf_ABadList_IsNullUntilTheNextMessage(double[] numbers)
    {
        AssertIsNullUntilTheNextMessage(PayloadOf(numbers));
    }

    [Fact]
    public void PlayheadOf_AMessageOfAnotherFormat_IsNullUntilTheNextMessage()
    {
        AssertIsNullUntilTheNextMessage(MessagePackSerialization.Serialize("text").ToArray());
    }

    [Fact]
    public void PlayheadOf_AMessageOnTheChannelOfTheOutputs_IsNull()
    {
        _messages.Set(OutputChannel, new LatestMessage(PayloadOf(0.25, 3), _time.Now));
        Assert.Null(_reader.PlayheadOf(ModulatorID));

        var payloadWithTime = MessagePackSerialization.Serialize((1234.5, Spread.Create(0.25, 3.0))).ToArray();
        _messages.Set(OutputChannel, new LatestMessage(payloadWithTime, _time.Now));
        Assert.Null(_reader.PlayheadOf(ModulatorID));
    }

    private void AssertIsNullUntilTheNextMessage(byte[] badPayload)
    {
        foreach (var cycle in new[] { 3, 4 })
        {
            Receive(badPayload);
            Assert.Null(_reader.PlayheadOf(ModulatorID));

            Receive(PayloadOf(0.25, cycle));
            Assert.Equal(new ModulatorPlayhead(0.25, cycle, 0), _reader.PlayheadOf(ModulatorID));
        }
    }

    private void Receive(byte[] payload) => _messages.Set(Channel, new LatestMessage(payload, _time.Now));

    // The bytes that the engine sends: the place in the loop and the number of loops.
    private static byte[] PayloadOf(params double[] numbers) =>
        MessagePackSerialization.Serialize(Spread.Create(numbers)).ToArray();
}
