// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Store;
using VL.Lib.Collections;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Core.Tests.Networking;

// The peer runs on a store in memory, and the messages are a fake. No Redis is used.
public sealed class EngineMessageReaderTests : IAsyncLifetime
{
    private const string Prefix = "cmix:test:numbers";
    private const string Name = "playhead:x";
    private const string OtherName = "beat";

    private readonly FakeTimeProvider _time = new();
    private readonly FakeLatestMessages _messages = new();
    private readonly SyncPeer _peer = SyncWaits.CreatePeer(new RecordingSyncTarget(), new InMemorySyncStore());
    private readonly EngineMessageReader _reader;

    public EngineMessageReaderTests()
    {
        var engineMessages = new EngineMessages(_messages, _time);
        engineMessages.Attach(_peer);
        _peer.Start(SyncWaits.Options("A") with { KeyPrefix = Prefix });
        _reader = new EngineMessageReader(engineMessages, _time);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        _peer.Stop();
        await _peer.Stopped;
    }

    [Fact]
    public void Read_AFreshMessage_IsItsNumbersAndItsAge()
    {
        Receive(Name, PayloadOf(0.25, 3));
        AssertReads(Name, 0, 0.25, 3);

        Wait(100);

        AssertReads(Name, 100, 0.25, 3);
    }

    [Fact]
    public void Read_TheBytesOfTheEngine_IsItsNumbers()
    {
        Receive(Name, Convert.FromHexString("92CB3FD0000000000000CB4008000000000000"));

        AssertReads(Name, 0, 0.25, 3);
    }

    [Fact]
    public void Read_AMessageOfAnotherFormat_IsNullUntilTheNextMessage()
    {
        byte[][] badPayloads =
        [
            [],
            MessagePackSerialization.Serialize("text").ToArray(),
            MessagePackSerialization.Serialize(4.5).ToArray(),
            MessagePackSerialization.Serialize<double[]>(null).ToArray(),
        ];

        foreach (var loops in new[] { 3, 4 })
        {
            foreach (var badPayload in badPayloads)
            {
                Receive(Name, badPayload);
                Assert.Null(_reader.Read(Name));
            }

            Receive(Name, PayloadOf(0.25, loops));
            AssertReads(Name, 0, 0.25, loops);
        }
    }

    [Fact]
    public void Read_AfterTheMessagesStopAndComeBack_IsNullThenTheNumbers()
    {
        Assert.Null(_reader.Read(Name));

        foreach (var loops in new[] { 3, 4 })
        {
            Receive(Name, PayloadOf(0.25, loops));
            AssertReads(Name, 0, 0.25, loops);

            Wait(501);
            Assert.Null(_reader.Read(Name));
        }
    }

    // The bytes change after the first read. A second decode would give another result.
    [Fact]
    public void Read_TheSameMessageTwice_DecodesItOnce()
    {
        var payload = PayloadOf(0.25, 3);
        Receive(Name, payload);
        AssertReads(Name, 0, 0.25, 3);

        PayloadOf(0.5, 4).CopyTo(payload, 0);

        AssertReads(Name, 0, 0.25, 3);
    }

    [Fact]
    public void Read_TheSameBadMessageTwice_DecodesItOnce()
    {
        var good = PayloadOf(0.25, 3);
        var payload = new byte[good.Length];
        Receive(Name, payload);
        Assert.Null(_reader.Read(Name));

        good.CopyTo(payload, 0);

        Assert.Null(_reader.Read(Name));
    }

    [Fact]
    public void Read_TwoNames_GivesEachItsNumbers()
    {
        foreach (var loops in new[] { 3, 4 })
        {
            Receive(Name, PayloadOf(0.25, loops));
            Receive(OtherName, PayloadOf(1260.25 + loops));

            AssertReads(Name, 0, 0.25, loops);
            AssertReads(OtherName, 0, 1260.25 + loops);
        }
    }

    private void AssertReads(string name, double ageMilliseconds, params double[] values)
    {
        var numbers = _reader.Read(name);

        Assert.NotNull(numbers);
        Assert.Equal(values, numbers.Values);
        Assert.Equal(ageMilliseconds, numbers.AgeMilliseconds);
    }

    private void Wait(int milliseconds) => _time.Now += milliseconds * _time.TimestampFrequency / 1000;

    private void Receive(string name, byte[] payload) =>
        _messages.Set($"{Prefix}:engine:{name}", new LatestMessage(payload, _time.Now));

    // The bytes that the engine sends.
    private static byte[] PayloadOf(params double[] numbers) =>
        MessagePackSerialization.Serialize(Spread.Create(numbers)).ToArray();
}
