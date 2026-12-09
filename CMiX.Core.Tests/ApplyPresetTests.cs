// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.RegularExpressions;
using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Networking;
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

namespace CMiX.Core.Tests
{
    // An apply changes the live filter to the preset as one undo step. The filter keeps its instance, its IDs, its name, its visibility and its solo.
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
            control.PrefabService.Name.Value = "My Mosaic";
            control.PrefabService.Visibility.Value = true;
            var solo = control.PrefabService.Solo.Value;

            manager.ApplyPreset(control, Dots);

            Assert.Equal("My Mosaic", control.PrefabService.Name.Value);
            Assert.True(control.PrefabService.Visibility.Value);
            Assert.Equal(solo, control.PrefabService.Solo.Value);
        }

        [Fact]
        public void ModelFor_OfAPreset_GivesTheIdsOfTheLiveFilterAndNoIdOfThePreset()
        {
            var manager = FilterListWithAMosaic(TestServiceProviderFactory.Create());
            var control = manager.ManagerData.Items[0];
            var preset = Dots;

            var cloneJson = JsonOf(ApplyPresetRules.ModelFor(control, preset));

            var presetGuids = Regex.Matches(JsonOf(preset.Model), ControlCloner.GuidPattern).Select(match => match.Value);
            Assert.NotEmpty(presetGuids);
            Assert.All(presetGuids, guid => Assert.DoesNotContain(guid, cloneJson));
            Assert.Equal(Regex.Matches(JsonOf(control.ToModel()), ControlCloner.GuidPattern).Select(match => match.Value),
                         Regex.Matches(cloneJson, ControlCloner.GuidPattern).Select(match => match.Value));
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
            Assert.DoesNotContain(recorder.Sent.OfType<MessageAddItem>(), message => message.Model.ID == control.ID);
        }

        [Fact]
        public void Undo_OfAnApplyPreset_GivesBackTheValuesTheModulatorsAndThePresetName()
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
            Assert.DoesNotContain(lfo, control.ModulatorManager.ManagerData.Items);

            undoManager.Undo();

            Assert.Same(lfo, Assert.Single(control.ModulatorManager.ManagerData.Items));
            Assert.Same(lfo, control.Roundness.BoundModulator);
            Assert.Equal(roundness, control.Roundness.Value);
            Assert.Equal("Tiles", control.PresetName);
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
            var renamed = model with { PrefabService = new PrefabServiceModel { Name = new GenericValueModel<string>("My Mosaic") } };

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
