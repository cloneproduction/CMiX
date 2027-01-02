using System.Text.Json;
using System.Text.Json.Nodes;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Foundation.Networking.Sync;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Factories;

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
                foreach (var item in array)
                    Collect(item, found);
                break;
        }
    }

    private static (IServiceProvider provider, PrefabManager compositions, Composition composition) NewComposition()
    {
        var provider = TestServiceProviderFactory.Create();
        var compositions = provider.GetRequiredService<PrefabManager>();
        compositions.Edits.AddItem(typeof(Composition));
        return (provider, compositions, (Composition)compositions.SelectedItem);
    }

    [Fact]
    public void CloneWithNewGuids_OfAComposition_SharesNoControlIdWithTheOriginal()
    {
        var (_, compositions, composition) = NewComposition();
        composition.LayerManager.Edits.AddItem(typeof(Layer));
        composition.ModifierManager.Edits.AddItem(typeof(AlphaModifier));

        var copy = compositions.Edits.DuplicateItem(composition);

        Assert.Empty(IdsOfControls(composition.ToModel()).Intersect(IdsOfControls(copy.ToModel())));
    }

    [Fact]
    public void ADuplicatedComposition_KeepsTheOutputMapping_ButHasItsOwnOutputControl()
    {
        var (_, compositions, composition) = NewComposition();

        var copy = (Composition)compositions.Edits.DuplicateItem(composition);

        Assert.Equal(composition.SelectedOutput.Value, copy.SelectedOutput.Value);
        Assert.NotEqual(composition.SelectedOutput.ID, copy.SelectedOutput.ID);
    }

    [Fact]
    public void CloneWithNewGuids_ThenAChangeOfTheOutputOfTheCopy_LeavesTheOriginal()
    {
        var (provider, compositions, composition) = NewComposition();
        var copy = (Composition)compositions.Edits.DuplicateItem(composition);
        var message = new CMiX.Foundation.Networking.Messages.MessageValueChanged { ID = copy.SelectedOutput.ID, Value = new CMiX.Foundation.BaseControls.GenericValueModel<int>(5) };
        var before = composition.SelectedOutput.Value;

        provider.GetRequiredService<ISyncTarget>().Apply(message);

        Assert.Equal(before, composition.SelectedOutput.Value);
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
        registry.AddressManager.Edits.AddItem(typeof(RedisAddress));
        var address = (RedisAddress)registry.AddressManager.SelectedItem;
        address.Value = "cmix:a";
        composition.ModifierManager.Edits.AddItem(typeof(AlphaModifier));
        var modifier = (ModulatableModifier)composition.ModifierManager.SelectedItem;
        modifier.ModulatorManager.Edits.AddItem(typeof(RedisFloatModulator));
        var modulator = (RedisFloatModulator)modifier.ModulatorManager.SelectedItem;
        modulator.SelectedAddress = address;
        modulator.Range.Maximum.Value = 0.5f;

        var copy = (Composition)compositions.Edits.DuplicateItem(composition);
        var copyModulator = (RedisFloatModulator)((ModulatableModifier)copy.ModifierManager.ManagerData.Items.First()).ModulatorManager.ManagerData.Items.First();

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
        composition.ModifierManager.Edits.AddItem(typeof(AlphaModifier));
        var modifier = (ModulatableModifier)composition.ModifierManager.SelectedItem;
        modifier.ModulatorManager.Edits.AddItem(typeof(FFTModulator));
        var modulator = (FFTModulator)modifier.ModulatorManager.SelectedItem;
        modulator.LowerMidRange.Maximum.Value = 0.5f;

        var copy = (Composition)compositions.Edits.DuplicateItem(composition);
        var copyModulator = (FFTModulator)((ModulatableModifier)copy.ModifierManager.ManagerData.Items.First()).ModulatorManager.ManagerData.Items.First();

        Assert.Equal(0.5f, copyModulator.LowerMidRange.Maximum.Value);
        Assert.NotEqual(modulator.ID, copyModulator.ID);
        Assert.NotEqual(modulator.LowerMidRange.ID, copyModulator.LowerMidRange.ID);
        Assert.NotEqual(modulator.LowerMidRange.Maximum.ID, copyModulator.LowerMidRange.Maximum.ID);
    }

    [Fact]
    public void CloneWithNewGuids_OfAGridWithABoundCount_KeepsTheCountAndBindsTheCopyOfTheModulator()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var grid = (GridModifier)factory.Create(typeof(GridModifier));
        grid.Count.X.Value = 4;
        grid.Count.Y.Value = 3;
        grid.Count.Z.Value = 2;
        grid.ModulatorManager.Edits.AddItem(typeof(RandomModulator));
        var modulator = (RandomModulator)grid.ModulatorManager.SelectedItem;
        grid.Count.Y.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs[0]));

        var copy = (GridModifier)factory.Create(ControlCloner.CloneWithNewGuids(grid.ToModel()));

        Assert.Equal([4, 3, 2], copy.Count.Bindables.Select(count => count.Value));
        Assert.Same(Assert.Single(copy.ModulatorManager.ManagerData.Items), copy.Count.Y.BoundModulator);
        Assert.NotEqual(modulator.ID, copy.Count.Y.ModulatorID);
        Assert.NotEqual(grid.Count.ID, copy.Count.ID);
    }

    // A Threshold with an LFO bound to Low.
    private static Threshold ThresholdWithABoundLFO(ControlFactory factory)
    {
        var threshold = (Threshold)factory.Create(typeof(Threshold));
        threshold.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        var lfo = (LFOModulator)threshold.ModulatorManager.ManagerData.Items[0];
        threshold.Low.SetModulatorCommand.Execute(new ModulatorOutputSelection(lfo, lfo.Outputs[0]));
        return threshold;
    }

    [Fact]
    public void CloneForLive_APresetAndALiveFilterWithABoundModulator_GivesTheAssignmentOfTheLiveFilter()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var preset = (ThresholdModel)ThresholdWithABoundLFO(factory).ToModel();
        var live = (ThresholdModel)ThresholdWithABoundLFO(factory).ToModel();

        var clone = (ThresholdModel)ControlCloner.CloneForLive(preset, live);

        Assert.NotNull(clone.Low.ModulatorID.Value);
        Assert.Equal(live.Low.ModulatorID, clone.Low.ModulatorID);
        Assert.Equal(live.Low.BoundOutputName, clone.Low.BoundOutputName);
    }

    [Fact]
    public void CloneForLive_AModel_LeavesTheModelUnchanged()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var preset = ThresholdWithABoundLFO(factory).ToModel();
        var live = factory.Create(typeof(Threshold)).ToModel();
        var before = JsonSerializer.Serialize(preset, preset.GetType(), ProjectSerializer.Options);

        ControlCloner.CloneForLive(preset, live);

        Assert.Equal(before, JsonSerializer.Serialize(preset, preset.GetType(), ProjectSerializer.Options));
    }
}
