using System.Text.Json;
using System.Text.Json.Nodes;
using CMiX.Core.Animations;
using CMiX.Core.Compositing;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Networking;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests
{
    // A copy gets new ids for the controls inside it. An id that points to something outside the copy stays.
    public class ControlClonerTests
    {
        private static IEnumerable<string> IdsOfControls(IControlModel model)
        {
            var found = new List<string>();
            Collect(JsonNode.Parse(JsonSerializer.Serialize(model, model.GetType(), ProjectSerializer.Options)), found);
            return found;
        }

        private static void Collect(JsonNode? node, List<string> found)
        {
            switch (node)
            {
                case JsonObject obj:
                    foreach (var pair in obj)
                    {
                        if (pair.Key == "ID" && pair.Value is JsonValue value && value.TryGetValue<string>(out var id))
                            found.Add(id);
                        else
                            Collect(pair.Value, found);
                    }
                    break;
                case JsonArray array:
                    foreach (var item in array) Collect(item, found);
                    break;
            }
        }

        private static (IServiceProvider provider, PrefabManager compositions, Composition composition) NewComposition()
        {
            var provider = TestServiceProviderFactory.Create();
            var compositions = provider.GetRequiredService<PrefabManager>();
            compositions.AddItem(typeof(Composition));
            return (provider, compositions, (Composition)compositions.SelectedItem);
        }

        [Fact]
        public void CloneWithNewGuids_OfAComposition_SharesNoControlIdWithTheOriginal()
        {
            var (_, compositions, composition) = NewComposition();
            composition.LayerManager.AddItem(typeof(Layer));
            composition.ModifierManager.AddItem(typeof(AlphaModifier));

            var copy = compositions.DuplicateItem(composition);

            Assert.Empty(IdsOfControls(composition.ToModel()).Intersect(IdsOfControls(copy.ToModel())));
        }

        [Fact]
        public void ADuplicatedComposition_KeepsTheOutputMapping_ButHasItsOwnOutputControl()
        {
            var (_, compositions, composition) = NewComposition();

            var copy = (Composition)compositions.DuplicateItem(composition);

            Assert.Equal(composition.SelectedOutputMappingID.Value, copy.SelectedOutputMappingID.Value);
            Assert.NotEqual(composition.SelectedOutputMappingID.ID, copy.SelectedOutputMappingID.ID);
        }

        [Fact]
        public void CloneWithNewGuids_ThenAChangeOfTheOutputOfTheCopy_LeavesTheOriginal()
        {
            var (provider, compositions, composition) = NewComposition();
            var copy = (Composition)compositions.DuplicateItem(composition);
            var message = new Networking.Messages.MessageValueChanged { ID = copy.SelectedOutputMappingID.ID, Value = new BaseControls.GenericValueModel<Guid>(Guid.NewGuid()) };
            var before = composition.SelectedOutputMappingID.Value;

            provider.GetRequiredService<ISyncTarget>().Apply(message);

            Assert.Equal(before, composition.SelectedOutputMappingID.Value);
        }

        [Fact]
        public void CloneWithNewGuids_TwiceOfOneModel_GivesDifferentIds()
        {
            var (_, _, composition) = NewComposition();
            var model = composition.ToModel();

            var first = ControlCloner.CloneWithNewGuids(model);
            var second = ControlCloner.CloneWithNewGuids(model);

            Assert.Empty(IdsOfControls(first).Intersect(IdsOfControls(second)));
        }

        [Fact]
        public void Clone_ARedisFloatModulator_KeepsTheSelectionAndTheRange()
        {
            var (provider, compositions, composition) = NewComposition();
            var registry = provider.GetRequiredService<RedisAddressRegistry>();
            registry.AddressManager.AddItem(typeof(RedisAddress));
            var address = (RedisAddress)registry.AddressManager.SelectedItem;
            address.Value = "cmix:a";
            composition.ModifierManager.AddItem(typeof(AlphaModifier));
            var modifier = (Modifier)composition.ModifierManager.SelectedItem;
            modifier.ModulatorManager.AddItem(typeof(RedisFloatModulator));
            var modulator = (RedisFloatModulator)modifier.ModulatorManager.SelectedItem;
            modulator.SelectedAddress = address;
            modulator.Range.Maximum.Value = 0.5f;

            var copy = (Composition)compositions.DuplicateItem(composition);
            var copyModulator = (RedisFloatModulator)((Modifier)copy.ModifierManager.ManagerData.Items.First()).ModulatorManager.ManagerData.Items.First();

            Assert.Same(address, copyModulator.SelectedAddress);
            Assert.Equal(0.5f, copyModulator.Range.Maximum.Value);
            Assert.NotEqual(modulator.ID, copyModulator.ID);
            Assert.NotEqual(modulator.Range.ID, copyModulator.Range.ID);
            Assert.NotEqual(modulator.Range.Maximum.ID, copyModulator.Range.Maximum.ID);
        }

        [Fact]
        public void Clone_AnFFTModulator_KeepsTheRangesWithNewIDs()
        {
            var (_, compositions, composition) = NewComposition();
            composition.ModifierManager.AddItem(typeof(AlphaModifier));
            var modifier = (Modifier)composition.ModifierManager.SelectedItem;
            modifier.ModulatorManager.AddItem(typeof(FFTModulator));
            var modulator = (FFTModulator)modifier.ModulatorManager.SelectedItem;
            modulator.LowerMidRange.Maximum.Value = 0.5f;

            var copy = (Composition)compositions.DuplicateItem(composition);
            var copyModulator = (FFTModulator)((Modifier)copy.ModifierManager.ManagerData.Items.First()).ModulatorManager.ManagerData.Items.First();

            Assert.Equal(0.5f, copyModulator.LowerMidRange.Maximum.Value);
            Assert.NotEqual(modulator.ID, copyModulator.ID);
            Assert.NotEqual(modulator.LowerMidRange.ID, copyModulator.LowerMidRange.ID);
            Assert.NotEqual(modulator.LowerMidRange.Maximum.ID, copyModulator.LowerMidRange.Maximum.ID);
        }

        // A Threshold with an LFO bound to Low.
        private static Threshold ThresholdWithABoundLFO(ControlFactory factory)
        {
            var threshold = (Threshold)factory.Create(typeof(Threshold));
            threshold.ModulatorManager.AddItem(typeof(LFOModulator));
            var lfo = (LFOModulator)threshold.ModulatorManager.ManagerData.Items[0];
            threshold.Low.SetModulatorCommand.Execute(new ModulatorOutputSelection(lfo, lfo.Outputs[0]));
            return threshold;
        }

        [Fact]
        public void CloneWithIdsOf_AThresholdPresetAndALiveThreshold_GivesEveryIdOfTheLiveThreshold()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
            var preset = factory.Create(typeof(Threshold)).ToModel();
            var live = (ThresholdModel)factory.Create(typeof(Threshold)).ToModel();

            var clone = (ThresholdModel)ControlCloner.CloneWithIdsOf(preset, live);

            Assert.Equal(IdsOfControls(live), IdsOfControls(clone));
            Assert.Equal(live.ID, clone.ID);
            Assert.Equal(live.ModulatorManager.ID, clone.ModulatorManager.ID);
            Assert.Equal(live.ModulatorManager.Hidden.ID, clone.ModulatorManager.Hidden.ID);
            Assert.Equal(live.Low.ID, clone.Low.ID);
        }

        [Fact]
        public void CloneWithIdsOf_APresetWithABoundModulator_GivesTheModulatorANewIdThatTheValuePointsTo()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
            var preset = (ThresholdModel)ThresholdWithABoundLFO(factory).ToModel();
            var live = (ThresholdModel)ThresholdWithABoundLFO(factory).ToModel();

            var clone = (ThresholdModel)ControlCloner.CloneWithIdsOf(preset, live);

            var modulatorId = Assert.Single(clone.ModulatorManager.ManagerData.Items).ID;
            Assert.NotEqual(Assert.Single(preset.ModulatorManager.ManagerData.Items).ID, modulatorId);
            Assert.NotEqual(Assert.Single(live.ModulatorManager.ManagerData.Items).ID, modulatorId);
            Assert.Equal(modulatorId, clone.Low.ModulatorID.Value);
            Assert.Equal(live.Low.ID, clone.Low.ID);
        }

        [Fact]
        public void CloneWithIdsOf_AModel_LeavesTheModelUnchanged()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
            var preset = ThresholdWithABoundLFO(factory).ToModel();
            var live = factory.Create(typeof(Threshold)).ToModel();
            var before = JsonSerializer.Serialize(preset, preset.GetType(), ProjectSerializer.Options);

            ControlCloner.CloneWithIdsOf(preset, live);

            Assert.Equal(before, JsonSerializer.Serialize(preset, preset.GetType(), ProjectSerializer.Options));
        }
    }
}
