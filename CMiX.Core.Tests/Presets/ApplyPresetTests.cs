// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.RegularExpressions;
using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Presets;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Core.Undo;
using CMiX.Shaders;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Presets
{
    // An apply changes the live filter to the preset as one undo step. The filter keeps its instance, its IDs, its name, its visibility, its solo and its modulators.
    public class ApplyPresetTests
    {
        private static Preset Dots => MosaicPresets.All()[3];

        private static Preset MosaicPreset => MosaicPresets.All()[1];

        // Gives the filter list of a layer that holds one Mosaic made by the factory.
        private static PrefabManager FilterListWithAMosaic(IServiceProvider provider)
        {
            var compositionManager = provider.GetRequiredService<PrefabManager>();
            compositionManager.AddItem(typeof(Composition));
            var composition = (Composition)compositionManager.SelectedItem;
            composition.LayerManager.AddItem(typeof(Layer));
            var layer = (Layer)composition.LayerManager.SelectedItem;
            layer.TextureModifierManager.AddItem(typeof(Mosaic));
            return layer.TextureModifierManager;
        }

        private sealed record Scene(PrefabManager Manager, Mosaic Mosaic, RecordingMessageSender Sent)
        {
            public LFOModulator AddLFO() => ApplyPresetTests.AddLFO(Mosaic);
        }

        private static Scene MosaicInAList()
        {
            var provider = TestServiceProviderFactory.Create();
            var manager = FilterListWithAMosaic(provider);
            var recorder = new RecordingMessageSender();
            provider.GetRequiredService<ControlMessenger>().Register(recorder);
            return new Scene(manager, (Mosaic)manager.ManagerData.Items[0], recorder);
        }

        private static LFOModulator AddLFO(TextureFilterBase filter)
        {
            filter.ModulatorManager.AddItem(typeof(LFOModulator));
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
            var manager = FilterListWithAMosaic(TestServiceProviderFactory.Create());
            var control = (Mosaic)manager.ManagerData.Items[0];
            var id = control.ID;

            manager.ApplyPreset(control, Dots);

            Assert.Same(control, manager.ManagerData.Items[0]);
            Assert.Equal(id, control.ID);
            Assert.Equal(1f, control.Roundness.Value);
            Assert.Equal(Read.Max, control.SizeBy.Value);
            Assert.Equal("Dots", control.PresetName);
        }

        [Fact]
        public void ResetItem_OfAMosaicWithAnotherPreset_ShowsTilesOnTheSameInstance()
        {
            var manager = FilterListWithAMosaic(TestServiceProviderFactory.Create());
            var control = (Mosaic)manager.ManagerData.Items[0];
            var tilesRoundness = control.Roundness.Value;
            manager.ApplyPreset(control, Dots);

            manager.ResetItem(control);

            Assert.Same(control, manager.ManagerData.Items[0]);
            Assert.Equal("Tiles", control.PresetName);
            Assert.Equal(tilesRoundness, control.Roundness.Value);
        }

        [Fact]
        public void ApplyPreset_OfAPreset_KeepsTheNameTheVisibilityAndTheSoloOfTheFilter()
        {
            var manager = FilterListWithAMosaic(TestServiceProviderFactory.Create());
            var control = (Mosaic)manager.ManagerData.Items[0];
            control.Name.Value = "My Mosaic";
            control.Hidden.Value = true;
            var solo = control.Solo.Value;

            manager.ApplyPreset(control, Dots);

            Assert.Equal("My Mosaic", control.Name.Value);
            Assert.True(control.Hidden.Value);
            Assert.Equal(solo, control.Solo.Value);
        }

        [Fact]
        public void ModelFor_OfAPreset_GivesNoIdOfThePreset()
        {
            var manager = FilterListWithAMosaic(TestServiceProviderFactory.Create());
            var control = manager.ManagerData.Items[0];
            var preset = Dots;

            var cloneJson = JsonOf(ApplyPresetRules.ModelFor(control, preset));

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

            manager.ApplyPreset(control, Dots);
            manager.ApplyPreset(control, MosaicPreset);

            Assert.Equal(steps + 2, undoManager.StepCount);

            undoManager.Undo();
            Assert.Same(control, manager.ManagerData.Items[0]);
            Assert.Equal(1f, control.Roundness.Value);
            Assert.Equal(Read.Max, control.SizeBy.Value);
            Assert.Equal("Dots", control.PresetName);

            undoManager.Undo();
            Assert.Equal(tilesRoundness, control.Roundness.Value);
            Assert.Equal("Tiles", control.PresetName);
        }

        [Fact]
        public void ApplyPreset_OfAFilter_SendsNoRemoveAndNoAddOfTheFilter()
        {
            var provider = TestServiceProviderFactory.Create();
            var manager = FilterListWithAMosaic(provider);
            var control = (Mosaic)manager.ManagerData.Items[0];
            var recorder = new RecordingMessageSender();
            provider.GetRequiredService<ControlMessenger>().Register(recorder);

            manager.ApplyPreset(control, Dots);

            Assert.DoesNotContain(recorder.Sent.OfType<MessageRemoveItem>(), message => message.ModelID == control.ID);
            Assert.DoesNotContain(recorder.Sent.OfType<MessageAddItem>(), message => ((IItemModel)message.Model).ID == control.ID);
        }

        public static TheoryData<string> Applies => new() { nameof(PrefabManager.ApplyPreset), nameof(PrefabManager.ResetItem) };

        private static void Apply(Scene scene, string apply)
        {
            if (apply == nameof(PrefabManager.ResetItem))
                scene.Manager.ResetItem(scene.Mosaic);
            else
                scene.Manager.ApplyPreset(scene.Mosaic, Dots);
        }

        private static MosaicModel ModelOfApply(string apply) =>
            (MosaicModel)(apply == nameof(PrefabManager.ResetItem) ? MosaicPresets.All()[0] : Dots).Model;

        [Theory]
        [MemberData(nameof(Applies))]
        public void ApplyOrReset_OfAFilterWithAnAssignedLFO_KeepsTheLFOAndItsAssignmentAndChangesTheValue(string apply)
        {
            var scene = MosaicInAList();
            var lfo = scene.AddLFO();
            Assign(scene.Mosaic.Roundness, lfo);
            scene.Mosaic.Roundness.Value = 0.3f;
            var output = scene.Mosaic.Roundness.BoundOutputName;
            scene.Sent.Sent.Clear();

            Apply(scene, apply);

            Assert.Same(lfo, Assert.Single(scene.Mosaic.ModulatorManager.ManagerData.Items));
            Assert.Same(lfo, scene.Mosaic.Roundness.BoundModulator);
            Assert.Equal(output, scene.Mosaic.Roundness.BoundOutputName);
            Assert.NotEqual(0.3f, scene.Mosaic.Roundness.Value);
            Assert.Equal(ModelOfApply(apply).Roundness.Value.Value, scene.Mosaic.Roundness.Value);
            Assert.Empty(scene.Sent.Sent.OfType<IListMessage>());
        }

        [Fact]
        public void ApplyPreset_OfAFilterWithAnAssignedInteger_KeepsTheAssignment()
        {
            var manager = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
            manager.AddItem(typeof(Ascii));
            var ascii = (Ascii)manager.SelectedItem;
            var lfo = AddLFO(ascii);
            Assign(ascii.GlyphCount, lfo);
            var preset = AsciiPresets.All().First(candidate => ((AsciiModel)candidate.Model).GlyphCount.Value.Value != ascii.GlyphCount.Value);

            manager.ApplyPreset(ascii, preset);

            Assert.Same(lfo, ascii.GlyphCount.BoundModulator);
            Assert.Equal("Cycles", ascii.GlyphCount.BoundOutputName);
            Assert.Equal(((AsciiModel)preset.Model).GlyphCount.Value.Value, ascii.GlyphCount.Value);
        }

        [Fact]
        public void ApplyPreset_OfASavedPresetWithAModulatorOnAFilterWithNone_TakesNoModulatorAndNoAssignment()
        {
            var scene = MosaicInAList();

            scene.Manager.ApplyPreset(scene.Mosaic, SavedPresetWithAnLFO());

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

            scene.Manager.ApplyPreset(scene.Mosaic, preset);

            Assert.Same(lfo, Assert.Single(scene.Mosaic.ModulatorManager.ManagerData.Items));
            Assert.Null(scene.Mosaic.Roundness.ModulatorID);
            Assert.Equal(PresetFingerprint.Of(preset.Model), PresetFingerprint.Of(scene.Mosaic.ToModel()));
        }

        [Fact]
        public void Of_AFilterWithANewModulatorThenAnAssignmentThenAValueChange_DiffersOnlyAfterTheValueChange()
        {
            var scene = MosaicInAList();
            var before = PresetFingerprint.Of(scene.Mosaic.ToModel());

            var lfo = scene.AddLFO();
            Assert.Equal(before, PresetFingerprint.Of(scene.Mosaic.ToModel()));

            Assign(scene.Mosaic.Roundness, lfo);
            Assert.Equal(before, PresetFingerprint.Of(scene.Mosaic.ToModel()));

            scene.Mosaic.Roundness.Value = 0.3f;
            Assert.NotEqual(before, PresetFingerprint.Of(scene.Mosaic.ToModel()));
        }

        [Fact]
        public void Undo_OfAnApplyPreset_GivesBackTheValuesAndThePresetNameAndKeepsTheAssignment()
        {
            var provider = TestServiceProviderFactory.Create();
            var undoManager = provider.GetRequiredService<UndoManager>();
            var manager = FilterListWithAMosaic(provider);
            var control = (Mosaic)manager.ManagerData.Items[0];
            control.ModulatorManager.AddItem(typeof(LFOModulator));
            var lfo = (LFOModulator)control.ModulatorManager.ManagerData.Items[0];
            control.Roundness.SetModulatorCommand.Execute(new ModulatorOutputSelection(lfo, lfo.Outputs[0]));
            var roundness = control.Roundness.Value;

            manager.ApplyPreset(control, Dots);
            Assert.Same(lfo, control.Roundness.BoundModulator);

            undoManager.Undo();

            Assert.Same(lfo, Assert.Single(control.ModulatorManager.ManagerData.Items));
            Assert.Same(lfo, control.Roundness.BoundModulator);
            Assert.Equal(roundness, control.Roundness.Value);
            Assert.Equal("Tiles", control.PresetName);
        }

        [Fact]
        public void ApplyPreset_OfColorMatrix_SendsOneMessage()
        {
            var provider = TestServiceProviderFactory.Create();
            var manager = provider.GetRequiredService<PrefabManager>();
            manager.AddItem(typeof(ColorMatrix));
            provider.GetRequiredService<ControlRegistry>().ActivateAll();
            var sender = new RecordingMessageSender();
            provider.GetRequiredService<ControlMessenger>().Register(sender);

            manager.ApplyPreset((ColorMatrix)manager.SelectedItem, ColorMatrixPresets.All().Single(preset => preset.Name == "RGB Shift"));

            Assert.IsType<MessageTransaction>(Assert.Single(sender.Outgoing));
            Assert.True(sender.Sent.Count > 1);
        }

        [Fact]
        public void ApplyPreset_WithAnotherNameInItsModel_ShowsTheNameOfThePreset()
        {
            var scene = MosaicInAList();

            scene.Manager.ApplyPreset(scene.Mosaic, new Preset("Renamed", Dots.Model));

            Assert.Equal("Renamed", scene.Mosaic.PresetName);
        }

        [Fact]
        public void ApplyPreset_TwoTimesTheSame_IsOneUndoStep()
        {
            var scene = MosaicInAList();
            var steps = scene.Manager.UndoManager.StepCount;

            scene.Manager.ApplyPreset(scene.Mosaic, Dots);
            scene.Manager.ApplyPreset(scene.Mosaic, Dots);

            Assert.Equal(steps + 1, scene.Manager.UndoManager.StepCount);
        }

        [Fact]
        public void ApplyPreset_ThenUndo_SendsThePresetNameEachTime()
        {
            var scene = MosaicInAList();
            scene.Sent.Sent.Clear();

            Apply(scene, nameof(PrefabManager.ApplyPreset));

            Assert.Equal("Dots", Assert.IsType<MessageSetPresetName>(scene.Sent.Sent.Last()).Name);
            scene.Sent.Sent.Clear();

            scene.Manager.UndoManager.Undo();

            Assert.Equal("Tiles", Assert.Single(scene.Sent.Sent.OfType<MessageSetPresetName>()).Name);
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

            manager.ApplyPreset(control, Dots);

            Assert.Equal(steps + 2, undoManager.StepCount);
            undoManager.Undo();
            Assert.Equal(0.3f, control.Roundness.Value);
            Assert.Equal("Tiles", control.PresetName);
            undoManager.Undo();
            Assert.Equal(tilesRoundness, control.Roundness.Value);
        }

        [Fact]
        public void ResetItem_OfAFilterRightAfterAValueChange_IsItsOwnUndoStep()
        {
            var provider = TestServiceProviderFactory.Create();
            var undoManager = provider.GetRequiredService<UndoManager>();
            var manager = FilterListWithAMosaic(provider);
            var control = (Mosaic)manager.ManagerData.Items[0];
            var tilesRoundness = control.Roundness.Value;
            var steps = undoManager.StepCount;
            undoManager.RecordAsOneStep(control, () => control.Roundness.Value = 0.3f);

            manager.ResetItem(control);

            Assert.Same(control, manager.ManagerData.Items[0]);
            Assert.Equal(tilesRoundness, control.Roundness.Value);
            Assert.Equal(steps + 2, undoManager.StepCount);
            undoManager.Undo();
            Assert.Equal(0.3f, control.Roundness.Value);
            undoManager.Undo();
            Assert.Equal(tilesRoundness, control.Roundness.Value);
        }

        [Fact]
        public void Of_OfAModelAndItsClone_IsTheSame()
        {
            var model = Dots.Model;

            Assert.Equal(PresetFingerprint.Of(model), PresetFingerprint.Of(ControlCloner.CloneWithNewGuids(model)));
        }

        [Fact]
        public void Of_AfterAPinChange_Differs()
        {
            var model = (MosaicModel)Dots.Model;
            var changed = model with { Roundness = ModulatableValueModel<float>.Of(0.5f) };

            Assert.NotEqual(PresetFingerprint.Of(model), PresetFingerprint.Of(changed));
        }

        [Fact]
        public void Of_OfAnAppliedFilter_EqualsTheFingerprintOfItsPreset()
        {
            var provider = TestServiceProviderFactory.Create();
            var manager = FilterListWithAMosaic(provider);
            var control = manager.ManagerData.Items[0];

            manager.ApplyPreset((Mosaic)control, Dots);

            Assert.Equal(PresetFingerprint.Of(Dots.Model), PresetFingerprint.Of(control.ToModel()));
        }

        [Fact]
        public void Of_ARenamedFilter_GivesTheSameFingerprint()
        {
            var model = (MosaicModel)Dots.Model;
            var renamed = model with { Name = new GenericValueModel<string>("My Mosaic") };

            Assert.Equal(PresetFingerprint.Of(model), PresetFingerprint.Of(renamed));
        }

        [Fact]
        public void Of_ASetAlphaWithATextureAndWithAnEmptySelector_GivesTheSameFingerprint()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
            var filter = (SetAlpha)factory.Create(typeof(SetAlpha));
            var empty = filter.ToModel();

            filter.TextureSelector.AddExistingItem(factory.Create(typeof(Gradient)));

            Assert.Single(((SetAlphaModel)filter.ToModel()).TextureSelector.ManagerData.Items);
            Assert.Equal(PresetFingerprint.Of(empty), PresetFingerprint.Of(filter.ToModel()));
        }
    }
}
