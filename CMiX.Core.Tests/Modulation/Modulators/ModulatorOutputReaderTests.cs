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
public sealed class ModulatorOutputReaderTests : IAsyncLifetime
{
    private const string Prefix = "cmix:test:outputs";
    private static readonly Guid ModulatorID = Guid.Parse("0A1B2C3D-4E5F-6071-8293-A4B5C6D7E8F9");
    private static readonly string Channel = $"{Prefix}:modulators:ModulatorOutput:{ModulatorID}:Value";

    private readonly FakeTimeProvider _time = new();
    private readonly FakeLatestMessages _messages = new();
    private readonly SyncPeer _peer = SyncWaits.CreatePeer(new RecordingSyncTarget(), new InMemorySyncStore());
    private readonly EngineMessages _engineMessages;
    private readonly ModulatorOutputReader _reader;

    public ModulatorOutputReaderTests()
    {
        _engineMessages = new EngineMessages(_messages, _time);
        _reader = new ModulatorOutputReader(_engineMessages);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        _peer.Stop();
        await _peer.Stopped;
    }

    [Fact]
    public void ValueOf_AFreshMessage_IsItsFirstNumber()
    {
        AttachAndStart();

        Receive(PayloadOf(0.25f, 0.5f));

        Assert.Equal(0.25f, Read());
    }

    [Fact]
    public void ValueOf_TheBytesOfTheEngine_IsTheirFirstNumber()
    {
        AttachAndStart();

        Receive(Convert.FromHexString("92CB40934A000000000092CA3E800000CA3F000000"));

        Assert.Equal(0.25f, Read());
    }

    [Fact]
    public void ValueOf_AMessageOfAnotherFormat_IsNullUntilTheNextMessage()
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
    public void ValueOf_AnEmptyList_IsNull()
    {
        AttachAndStart();

        Receive(PayloadOf());

        Assert.Null(Read());
    }

    [Fact]
    public void ValueOf_NoList_IsNull()
    {
        AttachAndStart();

        Receive(MessagePackSerialization.Serialize<(double, float[])>((1234.5, null)));

        Assert.Null(Read());
    }

    [Fact]
    public void ValueOf_AChannelWithNoMessage_IsNull()
    {
        AttachAndStart();

        Assert.Null(Read());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ValueOf_NoOutputName_IsNullAndReadsNothing(string outputName)
    {
        AttachAndStart();

        Assert.Null(_reader.ValueOf<float>(ModulatorID, outputName));
        Assert.Equal(0, _messages.ReadCount);
    }

    [Fact]
    public void ValueOf_AModulator_ReadsTheChannelOfThePatch()
    {
        AttachAndStart();

        _messages.Set("cmix:test:outputs:modulators:ModulatorOutput:0a1b2c3d-4e5f-6071-8293-a4b5c6d7e8f9:Value",
            new LatestMessage(PayloadOf(0.25f), _time.Now));

        Assert.Equal(0.25f, Read());
    }

    // The bytes change after the first read. A second decode would give another result.
    [Fact]
    public void ValueOf_TheSameMessageTwice_DecodesItOnce()
    {
        AttachAndStart();
        var payload = PayloadOf(0.25f);
        Receive(payload);
        Assert.Equal(0.25f, Read());

        PayloadOf(0.5f).CopyTo(payload, 0);

        Assert.Equal(0.25f, Read());
    }

    [Fact]
    public void ValueOf_TheSameBadMessageTwice_DecodesItOnce()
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
    public void ValueOf_AWholeNumber_IsTheNumberOfEachMessage()
    {
        AttachAndStart();

        foreach (var number in new[] { 3, 4 })
        {
            Receive(PayloadOf(number));

            Assert.Equal(number, Read<int>());
            Assert.Equal(number, Read<int>());
        }
    }

    [Fact]
    public void ValueOf_AnOnOrOff_IsTheStateOfEachMessage()
    {
        AttachAndStart();

        foreach (var isOn in new[] { true, false })
        {
            Receive(PayloadOf(isOn));

            Assert.Equal(isOn, Read<bool>());
            Assert.Equal(isOn, Read<bool>());
        }
    }

    [Fact]
    public void ValueOf_AWrongKind_IsNullForEachMessage()
    {
        AttachAndStart();

        for (var i = 0; i < 2; i++)
        {
            Receive(PayloadOf(true));
            Assert.Null(Read<float>());
            Assert.Null(Read<float>());
            Assert.Null(Read<int>());

            Receive(PayloadOf(0.25f));
            Assert.Null(Read<int>());
            Assert.Null(Read<int>());
            Assert.Null(Read<bool>());
        }
    }

    [Fact]
    public void ValueOf_OneMessageReadAsTwoTypes_GivesEachTypeItsValue()
    {
        AttachAndStart();
        Receive(PayloadOf(3));

        for (var i = 0; i < 2; i++)
        {
            Assert.Equal(3f, Read<float>());
            Assert.Equal(3, Read<int>());
            Assert.Null(Read<bool>());
        }
    }

    private void AttachAndStart()
    {
        _engineMessages.Attach(_peer);
        _peer.Start(SyncWaits.Options("A") with { KeyPrefix = Prefix });
    }

    private float? Read() => Read<float>();

    private T? Read<T>() where T : struct => _reader.ValueOf<T>(ModulatorID, "Value");

    private void Receive(byte[] payload) => _messages.Set(Channel, new LatestMessage(payload, _time.Now));

    private static byte[] PayloadOf(params float[] numbers) => PayloadOf<float>(numbers);

    // The bytes that the engine sends: its time and the values of the output.
    private static byte[] PayloadOf<T>(params T[] values) =>
        MessagePackSerialization.Serialize((1234.5, Spread.Create(values))).ToArray();
}
