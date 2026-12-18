// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.BaseControls;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Persistence;
using VL.Serialization.MessagePack;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Modulation.Modulators.Timed
{
    public class StepPatternTests
    {
        private static StepPattern PresetNamed(string name) => StepPatternPresets.All.Single(preset => preset.Name == name).Pattern;

        private static StepPattern ThroughJson(StepPattern pattern)
        {
            var json = JsonSerializer.Serialize(new GenericValueModel<StepPattern>(pattern), ProjectSerializer.Options);
            return JsonSerializer.Deserialize<GenericValueModel<StepPattern>>(json, ProjectSerializer.Options)!.Value;
        }

        [Fact]
        public void Equals_OfTwoPatternsWithTheSameValues_IsTrueWithTheSameHash()
        {
            var first = new StepPattern(new[] { 0f, 0.25f, 1f });
            var second = new StepPattern(new List<float> { 0f, 0.25f, 1f });

            Assert.Equal(first, second);
            Assert.Equal(first.GetHashCode(), second.GetHashCode());
        }

        [Fact]
        public void Equals_OfTwoPatternsWithOneOtherValue_IsFalse()
        {
            var first = new StepPattern(new[] { 0f, 0.25f, 1f });
            var second = new StepPattern(new[] { 0f, 0.5f, 1f });

            Assert.NotEqual(first, second);
        }

        [Fact]
        public void All_OfThePresets_GivesFiveNamedPatternsOf64ValuesFromZeroToOne()
        {
            Assert.Equal(new[] { "Ramp up", "Ramp down", "Triangle", "Alternate", "Flat" }, StepPatternPresets.All.Select(preset => preset.Name));
            foreach (var preset in StepPatternPresets.All)
            {
                Assert.Equal(StepPattern.ValueCount, preset.Pattern.Values.Count);
                Assert.All(preset.Pattern.Values, value => Assert.InRange(value, 0f, 1f));
            }
        }

        [Fact]
        public void RampUp_OverTheFirst16Steps_RisesFromZeroToOneAndRepeats()
        {
            var values = PresetNamed("Ramp up").Values;

            Assert.Equal(0f, values[0]);
            Assert.Equal(1f, values[15]);
            for (var step = 1; step < 16; step++)
                Assert.True(values[step] > values[step - 1], $"step {step}");
            Assert.Equal(values.Take(16), values.Skip(16).Take(16));
        }

        [Fact]
        public void Presets_OfTheOtherShapes_GiveTheirFirstValues()
        {
            Assert.Equal(1f, PresetNamed("Ramp down").Values[0]);
            Assert.Equal(0f, PresetNamed("Ramp down").Values[15]);
            Assert.Equal(0f, PresetNamed("Triangle").Values[0]);
            Assert.Equal(1f, PresetNamed("Triangle").Values[8]);
            Assert.Equal(new[] { 1f, 0f, 1f, 0f }, PresetNamed("Alternate").Values.Take(4));
            Assert.All(PresetNamed("Flat").Values, value => Assert.Equal(0.5f, value));
        }

        [Fact]
        public void Deserialize_OfAPreset_KeepsTheValues()
        {
            var loaded = ThroughJson(PresetNamed("Triangle"));

            Assert.Equal(PresetNamed("Triangle"), loaded);
        }

        [Fact]
        public void Deserialize_OfAValueMessageOnTheWire_KeepsTheValues()
        {
            var id = Guid.NewGuid();
            var bytes = SyncWaits.Envelope("peer", new MessageValueChanged(id, new GenericValueModel<StepPattern>(PresetNamed("Ramp up"))));

            var envelope = MessagePackSerialization.Deserialize<MessageEnvelope>(new ReadOnlyMemory<byte>(bytes));

            var message = Assert.IsType<MessageValueChanged>(envelope.Payload);
            var model = Assert.IsType<GenericValueModel<StepPattern>>(message.Value);
            Assert.Equal(id, message.ID);
            Assert.Equal(PresetNamed("Ramp up"), model.Value);
        }
    }
}
