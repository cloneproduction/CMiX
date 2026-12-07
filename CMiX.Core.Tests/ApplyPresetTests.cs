// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.RegularExpressions;
using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Modulation;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Presets;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Undo;
using CMiX.Shaders;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests
{
    // An apply swaps in a new filter built from the preset, as one undo step, and keeps the name, the visibility and the solo.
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
        public void ReplaceItem_WithAPresetModel_SwapsAnInstanceWithThePinsOfThePresetAtTheSameIndex()
        {
            var manager = FilterListWithAMosaic(TestServiceProviderFactory.Create());
            var control = (Mosaic)manager.ManagerData.Items[0];

            manager.ReplaceItem(control, ApplyPresetRules.ModelFor(control, Dots));

            var applied = Assert.IsType<Mosaic>(manager.ManagerData.Items[0]);
            Assert.NotSame(control, applied);
            Assert.Equal(1f, applied.Roundness.Value);
            Assert.Equal(Read.Max, applied.SizeBy.Value);
            Assert.Equal("Dots", applied.PresetName);
            Assert.NotEqual(control.ID, applied.ID);
        }

        [Fact]
        public void ResetItem_OfAMosaicWithAnotherPreset_ShowsTiles()
        {
            var manager = FilterListWithAMosaic(TestServiceProviderFactory.Create());
            var control = manager.ManagerData.Items[0];
            manager.ReplaceItem(control, ApplyPresetRules.ModelFor(control, Dots));

            manager.ResetItem(manager.ManagerData.Items[0]);

            Assert.Equal("Tiles", Assert.IsType<Mosaic>(manager.ManagerData.Items[0]).PresetName);
        }

        [Fact]
        public void ModelFor_OfAPreset_KeepsTheNameTheVisibilityAndTheSoloOfTheFilter()
        {
            var manager = FilterListWithAMosaic(TestServiceProviderFactory.Create());
            var control = (Mosaic)manager.ManagerData.Items[0];
            control.PrefabService.Name.Value = "My Mosaic";
            control.PrefabService.Visibility.Value = true;

            var model = (MosaicModel)ApplyPresetRules.ModelFor(control, Dots);
            manager.ReplaceItem(control, model);

            var applied = (Mosaic)manager.ManagerData.Items[0];
            Assert.Equal("My Mosaic", applied.PrefabService.Name.Value);
            Assert.True(applied.PrefabService.Visibility.Value);
            Assert.Equal(control.PrefabService.Solo.Value, applied.PrefabService.Solo.Value);
            var presetService = ((MosaicModel)Dots.Model).PrefabService;
            Assert.NotEqual(presetService.ID, model.PrefabService.ID);
            Assert.NotEqual(presetService.Name.ID, model.PrefabService.Name.ID);
            Assert.NotEqual(presetService.Visibility.ID, model.PrefabService.Visibility.ID);
            Assert.NotEqual(presetService.Solo.ID, model.PrefabService.Solo.ID);
        }

        [Fact]
        public void ModelFor_OfAPreset_GivesNewIdsToEveryValue()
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
        public void ReplaceItem_Twice_IsTwoUndoSteps()
        {
            var provider = TestServiceProviderFactory.Create();
            var undoManager = provider.GetRequiredService<UndoManager>();
            var manager = FilterListWithAMosaic(provider);
            var control = manager.ManagerData.Items[0];
            var steps = undoManager.StepCount;

            manager.ReplaceItem(control, ApplyPresetRules.ModelFor(control, Dots));
            var first = manager.ManagerData.Items[0];
            manager.ReplaceItem(first, ApplyPresetRules.ModelFor(first, MosaicPreset));

            Assert.Equal(steps + 2, undoManager.StepCount);

            undoManager.Undo();
            var afterOneUndo = Assert.IsType<Mosaic>(manager.ManagerData.Items[0]);
            Assert.Same(first, afterOneUndo);
            Assert.Equal(1f, afterOneUndo.Roundness.Value);
            Assert.Equal(Read.Max, afterOneUndo.SizeBy.Value);

            undoManager.Undo();
            Assert.Same(control, manager.ManagerData.Items[0]);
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
            var changed = model with { Roundness = ModulatableValueModel<float>.Of("Roundness", 0.5f) };

            Assert.NotEqual(PresetFingerprint.Of(model), PresetFingerprint.Of(changed));
        }

        [Fact]
        public void Of_OfAnAppliedFilter_EqualsTheFingerprintOfItsPreset()
        {
            var provider = TestServiceProviderFactory.Create();
            var manager = FilterListWithAMosaic(provider);
            var control = manager.ManagerData.Items[0];

            manager.ReplaceItem(control, ApplyPresetRules.ModelFor(control, Dots));
            var applied = manager.ManagerData.Items[0];

            Assert.Equal(PresetFingerprint.Of(Dots.Model), PresetFingerprint.Of(applied.ToModel()));
        }

        [Fact]
        public void Of_ARenamedFilter_GivesTheSameFingerprint()
        {
            var model = (MosaicModel)Dots.Model;
            var renamed = model with { PrefabService = new PrefabServiceModel { Name = new GenericValueModel<string>("My Mosaic") } };

            Assert.Equal(PresetFingerprint.Of(model), PresetFingerprint.Of(renamed));
        }
    }
}
