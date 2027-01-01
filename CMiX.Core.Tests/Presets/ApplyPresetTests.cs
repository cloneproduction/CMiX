// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.RegularExpressions;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Presets;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Prefabs;
using CMiX.Foundation.Undo;
using CMiX.Shaders;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Presets;

// An apply changes the live filter to the preset as one undo step. The filter keeps its instance, its IDs, its name, its visibility, its solo and its modulators.
public class ApplyPresetTests
{
    private static Preset Dots => MosaicPresets.All().Single(preset => preset.Name == "Dots");

    private static Preset MosaicPreset => MosaicPresets.All()[1];

    // Gives the filter list of a layer that holds one Mosaic made by the factory.
    private static PrefabManager FilterListWithAMosaic(IServiceProvider provider)
    {
        var compositionManager = provider.GetRequiredService<PrefabManager>();
        compositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)compositionManager.SelectedItem;
        composition.LayerManager.Edits.AddItem(typeof(Layer));
        var layer = (Layer)composition.LayerManager.SelectedItem;
        layer.TextureModifierManager.Edits.AddItem(typeof(Mosaic));
        return layer.TextureModifierManager;
    }

    private sealed record Scene(UndoManager UndoManager, Mosaic Mosaic, RecordingMessageSender Sent, PresetApplier Applier)
    {
        public LFOModulator AddLFO() => ApplyPresetTests.AddLFO(Mosaic);

        // The preset names that the messages give to the Mosaic, in order.
        public IEnumerable<string> SentPresetNames() =>
            Sent.Sent.OfType<MessageValueChanged>()
                .Where(message => message.ID == Mosaic.PresetName.ID)
                .Select(message => ((GenericValueModel<string>)message.Value).Value);
    }

    private static Scene MosaicInAList()
    {
        var provider = TestServiceProviderFactory.Create();
        var manager = FilterListWithAMosaic(provider);
        var recorder = new RecordingMessageSender();
        provider.GetRequiredService<ControlMessenger>().Register(recorder);
        return new Scene(provider.GetRequiredService<UndoManager>(), (Mosaic)manager.ManagerData.Items[0], recorder, provider.GetRequiredService<PresetApplier>());
    }

    private static LFOModulator AddLFO(TextureFilterBase filter)
    {
        filter.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        return (LFOModulator)filter.ModulatorManager.SelectedItem;
    }

    private static void Assign(IModulatorBindable value, IModulator modulator) =>
        value.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs.First(value.CanBind)));

    // A saved preset with a Roundness of 1 that an LFO moves.
    private static Preset SavedPresetWithAnLFO()
    {
        var mosaic = (Mosaic)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Mosaic));
        mosaic.Roundness.Value = 1f;
        Assign(mosaic.Roundness, AddLFO(mosaic));
        return Preset.Named("Saved", (MosaicModel)mosaic.ToModel());
    }

    private static string JsonOf(IControlModel model) =>
        JsonSerializer.Serialize(model, typeof(IControlModel), ProjectSerializer.Options);

    [Fact]
    public void ApplyPreset_OfDots_ChangesTheMosaicInPlace()
    {
        var provider = TestServiceProviderFactory.Create();
        var manager = FilterListWithAMosaic(provider);
        var control = (Mosaic)manager.ManagerData.Items[0];
        var id = control.ID;

        provider.GetRequiredService<PresetApplier>().ApplyPreset(control, Dots);

        Assert.Same(control, manager.ManagerData.Items[0]);
        Assert.Equal(id, control.ID);
        Assert.Equal(1f, control.Roundness.Value);
        Assert.Equal(Read.Max, control.SizeBy.Value);
        Assert.Equal("Dots", control.PresetName.Value);
    }

    [Fact]
    public void ApplyPreset_OfAPreset_KeepsTheNameTheVisibilityAndTheSoloOfTheFilter()
    {
        var provider = TestServiceProviderFactory.Create();
        var manager = FilterListWithAMosaic(provider);
        var control = (Mosaic)manager.ManagerData.Items[0];
        control.Name.Value = "My Mosaic";
        control.Hidden.Value = true;
        var solo = control.Solo.Value;

        provider.GetRequiredService<PresetApplier>().ApplyPreset(control, Dots);

        Assert.Equal("My Mosaic", control.Name.Value);
        Assert.True(control.Hidden.Value);
        Assert.Equal(solo, control.Solo.Value);
    }

    [Fact]
    public void CloneForLive_OfAPreset_GivesNoIdOfThePreset()
    {
        var manager = FilterListWithAMosaic(TestServiceProviderFactory.Create());
        var control = manager.ManagerData.Items[0];
        var preset = Dots;

        var cloneJson = JsonOf(ControlCloner.CloneForLive(preset.Model, control.ToModel()));

        var presetGuids = Regex.Matches(JsonOf(preset.Model), ControlCloner.GuidPattern).Select(match => match.Value);
        Assert.NotEmpty(presetGuids);
        Assert.All(presetGuids, guid => Assert.DoesNotContain(guid, cloneJson));
    }

    [Fact]
    public void ApplyPreset_Twice_IsTwoUndoSteps()
    {
        var provider = TestServiceProviderFactory.Create();
        var undoManager = provider.GetRequiredService<UndoManager>();
        var manager = FilterListWithAMosaic(provider);
        var control = (Mosaic)manager.ManagerData.Items[0];
        var tilesRoundness = control.Roundness.Value;
        var steps = undoManager.StepCount;
        var applier = provider.GetRequiredService<PresetApplier>();

        applier.ApplyPreset(control, Dots);
        applier.ApplyPreset(control, MosaicPreset);

        Assert.Equal(steps + 2, undoManager.StepCount);

        undoManager.Undo();
        Assert.Same(control, manager.ManagerData.Items[0]);
        Assert.Equal(1f, control.Roundness.Value);
        Assert.Equal(Read.Max, control.SizeBy.Value);
        Assert.Equal("Dots", control.PresetName.Value);

        undoManager.Undo();
        Assert.Equal(tilesRoundness, control.Roundness.Value);
        Assert.Equal("Tiles", control.PresetName.Value);
    }

    [Fact]
    public void ApplyPreset_OfAFilter_SendsNoRemoveAndNoAddOfTheFilter()
    {
        var provider = TestServiceProviderFactory.Create();
        var manager = FilterListWithAMosaic(provider);
        var control = (Mosaic)manager.ManagerData.Items[0];
        var recorder = new RecordingMessageSender();
        provider.GetRequiredService<ControlMessenger>().Register(recorder);

        provider.GetRequiredService<PresetApplier>().ApplyPreset(control, Dots);

        Assert.DoesNotContain(recorder.Sent.OfType<MessageRemoveItem>(), message => message.ModelID == control.ID);
        Assert.DoesNotContain(recorder.Sent.OfType<MessageAddItem>(), message => ((IItemModel)message.Model).ID == control.ID);
    }

    [Fact]
    public void ApplyPreset_OfAFilterWithAnAssignedLFO_KeepsTheLFOAndItsAssignmentAndChangesTheValue()
    {
        var scene = MosaicInAList();
        var lfo = scene.AddLFO();
        Assign(scene.Mosaic.Roundness, lfo);
        scene.Mosaic.Roundness.Value = 0.3f;
        var output = scene.Mosaic.Roundness.BoundOutputName;
        scene.Sent.Sent.Clear();

        scene.Applier.ApplyPreset(scene.Mosaic, Dots);

        Assert.Same(lfo, Assert.Single(scene.Mosaic.ModulatorManager.ManagerData.Items));
        Assert.Same(lfo, scene.Mosaic.Roundness.BoundModulator);
        Assert.Equal(output, scene.Mosaic.Roundness.BoundOutputName);
        Assert.NotEqual(0.3f, scene.Mosaic.Roundness.Value);
        Assert.Equal(((MosaicModel)Dots.Model).Roundness.Value.Value, scene.Mosaic.Roundness.Value);
        Assert.Empty(scene.Sent.Sent.OfType<IListMessage>());
    }

    [Fact]
    public void ApplyPreset_OfAFilterWithAnAssignedInteger_KeepsTheAssignment()
    {
        var provider = TestServiceProviderFactory.Create();
        var manager = provider.GetRequiredService<PrefabManager>();
        manager.Edits.AddItem(typeof(Ascii));
        var ascii = (Ascii)manager.SelectedItem;
        var lfo = AddLFO(ascii);
        Assign(ascii.GlyphCount, lfo);
        var preset = AsciiPresets.All().First(candidate => ((AsciiModel)candidate.Model).GlyphCount.Value.Value != ascii.GlyphCount.Value);

        provider.GetRequiredService<PresetApplier>().ApplyPreset(ascii, preset);

        Assert.Same(lfo, ascii.GlyphCount.BoundModulator);
        Assert.Equal("Cycles", ascii.GlyphCount.BoundOutputName);
        Assert.Equal(((AsciiModel)preset.Model).GlyphCount.Value.Value, ascii.GlyphCount.Value);
    }

    [Fact]
    public void ApplyPreset_OfASavedPresetWithAModulatorOnAFilterWithNone_TakesNoModulatorAndNoAssignment()
    {
        var scene = MosaicInAList();

        scene.Applier.ApplyPreset(scene.Mosaic, SavedPresetWithAnLFO());

        Assert.Equal(1f, scene.Mosaic.Roundness.Value);
        Assert.Empty(scene.Mosaic.ModulatorManager.ManagerData.Items);
        Assert.Null(scene.Mosaic.Roundness.ModulatorID);
        Assert.Null(scene.Mosaic.Roundness.BoundOutputName);
    }

    [Fact]
    public void ApplyPreset_OfASavedPresetWithAModulatorOnAFilterWithAnLFO_KeepsOnlyTheLFOOfTheFilter()
    {
        var scene = MosaicInAList();
        var lfo = scene.AddLFO();
        var preset = SavedPresetWithAnLFO();

        scene.Applier.ApplyPreset(scene.Mosaic, preset);

        Assert.Same(lfo, Assert.Single(scene.Mosaic.ModulatorManager.ManagerData.Items));
        Assert.Null(scene.Mosaic.Roundness.ModulatorID);
        Assert.True(PresetComparer.AreSame(preset.Model, scene.Mosaic.ToModel()));
    }

    [Fact]
    public void AreSame_AFilterWithANewModulatorThenAnAssignmentThenAValueChange_DiffersOnlyAfterTheValueChange()
    {
        var scene = MosaicInAList();
        var before = scene.Mosaic.ToModel();

        var lfo = scene.AddLFO();
        Assert.True(PresetComparer.AreSame(before, scene.Mosaic.ToModel()));

        Assign(scene.Mosaic.Roundness, lfo);
        Assert.True(PresetComparer.AreSame(before, scene.Mosaic.ToModel()));

        scene.Mosaic.Roundness.Value = 0.3f;
        Assert.False(PresetComparer.AreSame(before, scene.Mosaic.ToModel()));
    }

    [Fact]
    public void Undo_OfAnApplyPreset_GivesBackTheValuesAndThePresetNameAndKeepsTheAssignment()
    {
        var provider = TestServiceProviderFactory.Create();
        var undoManager = provider.GetRequiredService<UndoManager>();
        var manager = FilterListWithAMosaic(provider);
        var control = (Mosaic)manager.ManagerData.Items[0];
        control.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        var lfo = (LFOModulator)control.ModulatorManager.ManagerData.Items[0];
        control.Roundness.SetModulatorCommand.Execute(new ModulatorOutputSelection(lfo, lfo.Outputs[0]));
        var roundness = control.Roundness.Value;

        provider.GetRequiredService<PresetApplier>().ApplyPreset(control, Dots);
        Assert.Same(lfo, control.Roundness.BoundModulator);

        undoManager.Undo();

        Assert.Same(lfo, Assert.Single(control.ModulatorManager.ManagerData.Items));
        Assert.Same(lfo, control.Roundness.BoundModulator);
        Assert.Equal(roundness, control.Roundness.Value);
        Assert.Equal("Tiles", control.PresetName.Value);
    }

    [Fact]
    public void ApplyPreset_OfColorMatrix_SendsOneMessage()
    {
        var provider = TestServiceProviderFactory.Create();
        var manager = provider.GetRequiredService<PrefabManager>();
        manager.Edits.AddItem(typeof(ColorMatrix));
        provider.GetRequiredService<ControlRegistry>().ActivateAll();
        var sender = new RecordingMessageSender();
        provider.GetRequiredService<ControlMessenger>().Register(sender);

        provider.GetRequiredService<PresetApplier>().ApplyPreset((ColorMatrix)manager.SelectedItem, ColorMatrixPresets.All().Single(preset => preset.Name == "Invert Lightness RGB"));

        Assert.IsType<MessageTransaction>(Assert.Single(sender.Outgoing));
        Assert.True(sender.Sent.Count > 1);
    }

    [Fact]
    public void ApplyPreset_WithAnotherNameInItsModel_ShowsTheNameOfThePreset()
    {
        var scene = MosaicInAList();

        scene.Applier.ApplyPreset(scene.Mosaic, new Preset("Renamed", Dots.Model));

        Assert.Equal("Renamed", scene.Mosaic.PresetName.Value);
    }

    [Fact]
    public void ApplyPreset_TwoTimesTheSame_IsOneUndoStep()
    {
        var scene = MosaicInAList();
        var steps = scene.UndoManager.StepCount;

        scene.Applier.ApplyPreset(scene.Mosaic, Dots);
        scene.Applier.ApplyPreset(scene.Mosaic, Dots);

        Assert.Equal(steps + 1, scene.UndoManager.StepCount);
    }

    [Fact]
    public void ApplyPreset_ThenUndo_SendsThePresetNameEachTime()
    {
        var scene = MosaicInAList();
        scene.Sent.Sent.Clear();

        scene.Applier.ApplyPreset(scene.Mosaic, Dots);

        var last = Assert.IsType<MessageValueChanged>(scene.Sent.Sent.Last());
        Assert.Equal(scene.Mosaic.PresetName.ID, last.ID);
        Assert.Equal("Dots", Assert.Single(scene.SentPresetNames()));
        scene.Sent.Sent.Clear();

        scene.UndoManager.Undo();

        Assert.Equal("Tiles", Assert.Single(scene.SentPresetNames()));
    }

    [Fact]
    public void ApplyPreset_RightAfterAValueChange_IsItsOwnUndoStep()
    {
        var provider = TestServiceProviderFactory.Create();
        var undoManager = provider.GetRequiredService<UndoManager>();
        var manager = FilterListWithAMosaic(provider);
        var control = (Mosaic)manager.ManagerData.Items[0];
        var tilesRoundness = control.Roundness.Value;
        var steps = undoManager.StepCount;
        undoManager.RecordAsOneStep(control, () => control.Roundness.Value = 0.3f);

        provider.GetRequiredService<PresetApplier>().ApplyPreset(control, Dots);

        Assert.Equal(steps + 2, undoManager.StepCount);
        undoManager.Undo();
        Assert.Equal(0.3f, control.Roundness.Value);
        Assert.Equal("Tiles", control.PresetName.Value);
        undoManager.Undo();
        Assert.Equal(tilesRoundness, control.Roundness.Value);
    }

    [Fact]
    public void AreSame_OfAModelAndItsClone_IsTheSame()
    {
        var model = Dots.Model;

        Assert.True(PresetComparer.AreSame(model, ControlCloner.CloneWithNewGuids(model)));
    }

    [Fact]
    public void AreSame_AfterAPinChange_Differs()
    {
        var model = (MosaicModel)Dots.Model;
        var changed = model with { Roundness = ModulatableValueModel<float>.Of(0.5f) };

        Assert.False(PresetComparer.AreSame(model, changed));
    }

    [Fact]
    public void AreSame_OfAnAppliedFilter_EqualsItsPreset()
    {
        var provider = TestServiceProviderFactory.Create();
        var manager = FilterListWithAMosaic(provider);
        var control = manager.ManagerData.Items[0];

        provider.GetRequiredService<PresetApplier>().ApplyPreset((Mosaic)control, Dots);

        Assert.True(PresetComparer.AreSame(Dots.Model, control.ToModel()));
    }

    [Fact]
    public void AreSame_ARenamedFilter_IsTheSame()
    {
        var model = (MosaicModel)Dots.Model;
        var renamed = model with { Name = new GenericValueModel<string>("My Mosaic") };

        Assert.True(PresetComparer.AreSame(model, renamed));
    }

    [Fact]
    public void AreSame_ASetAlphaWithATextureAndWithAnEmptySelector_IsTheSame()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var filter = (SetAlpha)factory.Create(typeof(SetAlpha));
        var empty = filter.ToModel();

        filter.AlphaSelector.Edits.AddExistingItem(factory.Create(typeof(Gradient)));

        Assert.Single(((SetAlphaModel)filter.ToModel()).AlphaSelector.ManagerData.Items);
        Assert.True(PresetComparer.AreSame(empty, filter.ToModel()));
    }
}
