// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.Colors;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Networking.Messages;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Core.Tests.Colors;

public class RampJsonTests
{
    private static Ramp ThreeStops() => new(
    [
        new RampStop(0f, "#FF000000"),
        new RampStop(0.25f, "#80FF0000"),
        new RampStop(1f, "#FFFFFFFF"),
    ]);

    [Fact]
    public void Equals_TwoRampsWithTheSameStops_IsTrueAndOneMoreStopIsFalse()
    {
        Assert.Equal(Ramp.Default(), Ramp.Default());
        Assert.Equal(Ramp.Default().GetHashCode(), Ramp.Default().GetHashCode());
        Assert.NotEqual(Ramp.Default(), ThreeStops());
    }

    private static IReadOnlyList<RampStop> StopsOutOfOrder() =>
    [
        new RampStop(1f, "#FFFFFFFF"),
        new RampStop(0.25f, "#80FF0000"),
        new RampStop(0f, "#FF000000"),
    ];

    [Fact]
    public void Stops_OfARampMadeFromStopsOutOfOrder_AreInTheOrderOfThePosition()
    {
        var ramp = new Ramp(StopsOutOfOrder());

        Assert.Equal(ThreeStops().Stops, ramp.Stops);
        Assert.Equal(ThreeStops(), ramp);
        Assert.Equal(ThreeStops().GetHashCode(), ramp.GetHashCode());
    }

    [Fact]
    public void Stops_OfARampWithTwoStopsAtOnePosition_KeepTheirOrder()
    {
        var ramp = new Ramp(
        [
            new RampStop(0.5f, "#FF0000FF"),
            new RampStop(0f, "#FF000000"),
            new RampStop(0.5f, "#FF00FF00"),
            new RampStop(0.5f, "#FFFF0000"),
        ]);

        Assert.Equal(["#FF000000", "#FF0000FF", "#FF00FF00", "#FFFF0000"], ramp.Stops.Select(stop => stop.Color));
    }

    [Fact]
    public void Stops_OfARampMadeFromAListThatChangesLater_StayTheSame()
    {
        var stops = StopsOutOfOrder().ToList();
        var ramp = new Ramp(stops);

        stops.Add(new RampStop(0.1f, "#FF00FF00"));

        Assert.Equal(ThreeStops().Stops, ramp.Stops);
    }

    [Fact]
    public void Deserialize_OfJsonWithStopsOutOfOrder_PutsTheStopsInOrder()
    {
        var json = """{"Stops":[{"Position":1,"Color":"#FFFFFFFF"},{"Position":0.25,"Color":"#80FF0000"},{"Position":0,"Color":"#FF000000"}]}""";

        var loaded = JsonSerializer.Deserialize<Ramp>(json, ProjectSerializer.Options)!;

        Assert.Equal(ThreeStops().Stops, loaded.Stops);
    }

    [Fact]
    public void Deserialize_OfJsonWithNoStops_GivesARampWithNoStops()
    {
        var loaded = JsonSerializer.Deserialize<Ramp>("""{"Stops":null}""", ProjectSerializer.Options)!;

        Assert.Null(loaded.Stops);
    }

    [Fact]
    public void Deserialize_OfWireBytesWithStopsOutOfOrder_PutsTheStopsInOrder()
    {
        var bytes = MessagePackSerialization.Serialize(new Dictionary<string, IReadOnlyList<RampStop>> { ["Stops"] = StopsOutOfOrder() });

        var loaded = MessagePackSerialization.Deserialize<Ramp>(new ReadOnlyMemory<byte>(bytes));

        Assert.Equal(ThreeStops().Stops, loaded.Stops);
    }

    private static Ramp ThroughJson(Ramp ramp)
    {
        var json = JsonSerializer.Serialize(new GenericValueModel<Ramp>(ramp), ProjectSerializer.Options);
        return JsonSerializer.Deserialize<GenericValueModel<Ramp>>(json, ProjectSerializer.Options)!.Value;
    }

    [Fact]
    public void Deserialize_OfTheDefault_KeepsTheStops()
    {
        var loaded = ThroughJson(Ramp.Default());

        Assert.Equal(Ramp.Default().Stops, loaded.Stops);
    }

    [Fact]
    public void Deserialize_OfThreeStops_KeepsTheStopsInTheirOrder()
    {
        var loaded = ThroughJson(ThreeStops());

        Assert.Equal(ThreeStops().Stops, loaded.Stops);
    }

    [Fact]
    public void Deserialize_OfAValueMessageOnTheWire_KeepsTheStops()
    {
        var id = Guid.NewGuid();
        var bytes = SyncWaits.Envelope("peer", new MessageValueChanged(id, new GenericValueModel<Ramp>(ThreeStops())));

        var envelope = MessagePackSerialization.Deserialize<MessageEnvelope>(new ReadOnlyMemory<byte>(bytes));

        var message = Assert.IsType<MessageValueChanged>(envelope.Payload);
        var model = Assert.IsType<GenericValueModel<Ramp>>(message.Value);
        Assert.Equal(id, message.ID);
        Assert.Equal(ThreeStops().Stops, model.Value.Stops);
    }

    [Fact]
    public void Change_OfTheWalker_GivesARampWithOneMoreStop()
    {
        var value = new FakeValueSync().CreateActive<Ramp>();
        value.Value = Ramp.Default();
        var walked = new WalkedValue(value);

        walked.Change(0);

        var changed = Assert.IsType<Ramp>(walked.Value);
        Assert.NotEqual(Ramp.Default().Stops, changed.Stops);
        Assert.Equal(3, changed.Stops.Count);
    }
}
