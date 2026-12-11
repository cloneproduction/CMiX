// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.BaseControls;
using CMiX.Core.Colors;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Persistence;
using VL.Serialization.MessagePack;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Colors
{
    public class RampJsonTests
    {
        private static Ramp ThreeStops() => new(new[]
        {
            new RampStop(0f, "#FF000000"),
            new RampStop(0.25f, "#80FF0000"),
            new RampStop(1f, "#FFFFFFFF"),
        });

        [Fact]
        public void Equals_TwoRampsWithTheSameStops_IsTrueAndOneMoreStopIsFalse()
        {
            Assert.Equal(Ramp.Default(), Ramp.Default());
            Assert.Equal(Ramp.Default().GetHashCode(), Ramp.Default().GetHashCode());
            Assert.NotEqual(Ramp.Default(), ThreeStops());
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
}
