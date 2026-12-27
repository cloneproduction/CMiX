// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Store;
using VL.Lib.Collections;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Core.Tests.Modulation.Modulators;

// The peer runs on a store in memory, and the messages are a fake. No Redis is used.
public sealed class ModulatorOutputReaderTests : IAsyncLifetime
{
    private const string Prefix = "cmix:test:outputs";
    private static readonly Guid ModulatorID = Guid.Parse("0A1B2C3D-4E5F-6071-8293-A4B5C6D7E8F9");
    private static readonly string Channel = $"{Prefix}:modulators:ModulatorOutput:{ModulatorID}:Value";
    private static readonly string PlayheadChannel = $"{Prefix}:modulators:ModulatorOutput:{ModulatorID}:Playhead";

    private readonly FakeTimeProvider _time = new();
    private readonly FakeLatestMessages _messages = new();
    private readonly SyncPeer _peer = SyncWaits.CreatePeer(new RecordingSyncTarget(), new InMemorySyncStore());
    private readonly EngineMessages _engineMessages;
    private readonly ModulatorOutputReader _reader;

    public ModulatorOutputReaderTests()
    {
        _engineMessages = new EngineMessages(_messages, _time);
        _reader = new ModulatorOutputReader(_engineMessages, _time);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        _peer.Stop();
        await _peer.Stopped;
    }

    [Fact]
    public void FloatOf_AFreshMessage_IsItsFirstNumber()
    {
        AttachAndStart();

        Receive(PayloadOf(0.25f, 0.5f));

        Assert.Equal(0.25f, Read());
    }

    [Fact]
    public void FloatOf_TheBytesOfTheEngine_IsTheirFirstNumber()
    {
        AttachAndStart();

        Receive(Convert.FromHexString("92CB40934A000000000092CA3E800000CA3F000000"));

        Assert.Equal(0.25f, Read());
    }

    [Fact]
    public void FloatOf_AMessageOfAnotherFormat_IsNullUntilTheNextMessage()
    {
        AttachAndStart();

        foreach (var number in new[] { 0.25f, 0.5f })
        {
            Receive(MessagePackSerialization.Serialize("text"));
            Assert.Null(Read());

            Receive(PayloadOf(number));
            Assert.Equal(number, Read());
        }
    }

    [Fact]
    public void FloatOf_AnEmptyList_IsNull()
    {
        AttachAndStart();

        Receive(PayloadOf());

        Assert.Null(Read());
    }

    [Fact]
    public void FloatOf_NoList_IsNull()
    {
        AttachAndStart();

        Receive(MessagePackSerialization.Serialize<(double, float[])>((1234.5, null)));

        Assert.Null(Read());
    }

    [Fact]
    public void FloatOf_AChannelWithNoMessage_IsNull()
    {
        AttachAndStart();

        Assert.Null(Read());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void FloatOf_NoOutputName_IsNullAndReadsNothing(string outputName)
    {
        AttachAndStart();

        Assert.Null(_reader.FloatOf(ModulatorID, outputName));
        Assert.Equal(0, _messages.ReadCount);
    }

    [Fact]
    public void FloatOf_AModulator_ReadsTheChannelOfThePatch()
    {
        AttachAndStart();

        _messages.Set("cmix:test:outputs:modulators:ModulatorOutput:0a1b2c3d-4e5f-6071-8293-a4b5c6d7e8f9:Value",
            new LatestMessage(PayloadOf(0.25f), _time.Now));

        Assert.Equal(0.25f, Read());
    }

    // The bytes change after the first read. A second decode would give another result.
    [Fact]
    public void FloatOf_TheSameMessageTwice_DecodesItOnce()
    {
        AttachAndStart();
        var payload = PayloadOf(0.25f);
        Receive(payload);
        Assert.Equal(0.25f, Read());

        PayloadOf(0.5f).CopyTo(payload, 0);

        Assert.Equal(0.25f, Read());
    }

    [Fact]
    public void FloatOf_TheSameBadMessageTwice_DecodesItOnce()
    {
        AttachAndStart();
        var good = PayloadOf(0.25f);
        var payload = new byte[good.Length];
        Receive(payload);
        Assert.Null(Read());

        good.CopyTo(payload, 0);

        Assert.Null(Read());
    }

    [Fact]
    public void PlayheadOf_AFreshMessage_IsItsPhaseItsCycleAndItsAge()
    {
        AttachAndStart();
        ReceivePlayhead(PlayheadPayloadOf(0.25, 3));

        Assert.Equal(new ModulatorPlayhead(0.25, 3, 0), _reader.PlayheadOf(ModulatorID));

        _time.Now += _time.TimestampFrequency / 10;

        Assert.Equal(new ModulatorPlayhead(0.25, 3, 100), _reader.PlayheadOf(ModulatorID));
    }

    [Theory]
    [InlineData(16_777_217)]
    [InlineData(2_000_000_001)]
    public void PlayheadOf_ManyLoops_IsTheExactCycle(int cycle)
    {
        AttachAndStart();

        ReceivePlayhead(PlayheadPayloadOf(0.25, cycle));

        Assert.Equal(cycle, _reader.PlayheadOf(ModulatorID).Cycle);
    }

    [Theory]
    [InlineData(new double[0])]
    [InlineData(new[] { 0.25 })]
    [InlineData(new[] { 0.25, 3, 1 })]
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
        AssertIsNullUntilTheNextMessage(PlayheadPayloadOf(numbers));
    }

    [Fact]
    public void PlayheadOf_AMessageOfAnotherFormat_IsNullUntilTheNextMessage()
    {
        AssertIsNullUntilTheNextMessage(MessagePackSerialization.Serialize("text").ToArray());
    }

    private void AssertIsNullUntilTheNextMessage(byte[] badPayload)
    {
        AttachAndStart();

        foreach (var cycle in new[] { 3, 4 })
        {
            ReceivePlayhead(badPayload);
            Assert.Null(_reader.PlayheadOf(ModulatorID));

            ReceivePlayhead(PlayheadPayloadOf(0.25, cycle));
            Assert.Equal(new ModulatorPlayhead(0.25, cycle, 0), _reader.PlayheadOf(ModulatorID));
        }
    }

    private void AttachAndStart()
    {
        _engineMessages.Attach(_peer);
        _peer.Start(SyncWaits.Options("A") with { KeyPrefix = Prefix });
    }

    private float? Read() => _reader.FloatOf(ModulatorID, "Value");

    private void Receive(byte[] payload) => _messages.Set(Channel, new LatestMessage(payload, _time.Now));

    private void ReceivePlayhead(byte[] payload) =>
        _messages.Set(PlayheadChannel, new LatestMessage(payload, _time.Now));

    private static byte[] PlayheadPayloadOf(params double[] numbers) =>
        MessagePackSerialization.Serialize((1234.5, Spread.Create(numbers))).ToArray();

    // The bytes that the engine sends: its time and the numbers of the output.
    private static byte[] PayloadOf(params float[] numbers) =>
        MessagePackSerialization.Serialize((1234.5, Spread.Create(numbers))).ToArray();
}
