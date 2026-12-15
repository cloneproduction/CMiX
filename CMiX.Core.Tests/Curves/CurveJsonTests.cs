// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.BaseControls;
using CMiX.Core.Curves;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Persistence;
using VL.Serialization.MessagePack;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Curves
{
    public class CurveJsonTests
    {
        private static Curve ThreePoints() => new(new[]
        {
            new CurvePoint(0f, 0.1f, CurvePointShape.Hold, 0f),
            new CurvePoint(0.25f, 0.8f, CurvePointShape.Corner, -0.5f),
            new CurvePoint(1f, 1f, CurvePointShape.Smooth, 0.3f),
        });

        private static Curve ThroughJson(Curve curve)
        {
            var json = JsonSerializer.Serialize(new GenericValueModel<Curve>(curve), ProjectSerializer.Options);
            return JsonSerializer.Deserialize<GenericValueModel<Curve>>(json, ProjectSerializer.Options)!.Value;
        }

        [Fact]
        public void Deserialize_OfTheIdentity_KeepsThePoints()
        {
            var loaded = ThroughJson(Curve.Identity());

            Assert.Equal(Curve.Identity().Points, loaded.Points);
        }

        [Fact]
        public void Deserialize_OfThreePoints_KeepsThePointsInTheirOrder()
        {
            var loaded = ThroughJson(ThreePoints());

            Assert.Equal(ThreePoints().Points, loaded.Points);
        }

        [Fact]
        public void Deserialize_OfAValueMessageOnTheWire_KeepsThePoints()
        {
            var id = Guid.NewGuid();
            var bytes = SyncWaits.Envelope("peer", new MessageValueChanged(id, new GenericValueModel<Curve>(ThreePoints())));

            var envelope = MessagePackSerialization.Deserialize<MessageEnvelope>(new ReadOnlyMemory<byte>(bytes));

            var message = Assert.IsType<MessageValueChanged>(envelope.Payload);
            var model = Assert.IsType<GenericValueModel<Curve>>(message.Value);
            Assert.Equal(id, message.ID);
            Assert.Equal(ThreePoints().Points, model.Value.Points);
        }

        [Fact]
        public void Change_OfTheWalker_GivesACurveWithOneMorePoint()
        {
            var value = new FakeValueSync().CreateActive<Curve>();
            value.Value = Curve.Identity();
            var walked = new WalkedValue(value);

            walked.Change(0);

            var changed = Assert.IsType<Curve>(walked.Value);
            Assert.Equal(3, changed.Points.Count);
        }
    }
}
