// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Processors;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests
{
    public class SoloRulesTests
    {
        private static Composition AddComposition(Project project, int layerCount)
        {
            project.CompositionManager.AddItem(typeof(Composition));
            var composition = (Composition)project.CompositionManager.ManagerData.SelectedItem;
            for (var i = 0; i < layerCount; i++)
                composition.LayerManager.AddItem(typeof(Layer));

            return composition;
        }

        private static List<IPrefab> Layers(Composition composition) => composition.LayerManager.ManagerData.Items.Cast<IPrefab>().ToList();

        [Fact]
        public void IsAnyOn_ANewProject_IsFalse()
        {
            var provider = TestServiceProviderFactory.Create();
            AddComposition(provider.GetRequiredService<Project>(), 2);

            Assert.False(provider.GetRequiredService<SoloRules>().IsAnyOn);
        }

        [Fact]
        public void IsAnyOn_ASoloOnALayer_IsTrue()
        {
            var provider = TestServiceProviderFactory.Create();
            var layers = Layers(AddComposition(provider.GetRequiredService<Project>(), 2));

            layers[1].PrefabService.Solo.Value = true;

            Assert.True(provider.GetRequiredService<SoloRules>().IsAnyOn);
        }

        [Fact]
        public void ClearAll_SolosOnLayersOfTwoCompositionsAndOnAFilter_ClearsEverySolo()
        {
            var provider = TestServiceProviderFactory.Create();
            var project = provider.GetRequiredService<Project>();
            var rules = provider.GetRequiredService<SoloRules>();
            var first = AddComposition(project, 2);
            var second = AddComposition(project, 2);
            first.TextureModifierManager.AddItem(typeof(Blur));
            first.TextureModifierManager.AddItem(typeof(Blur));
            var filter = (IPrefab)first.TextureModifierManager.ManagerData.Items[0];
            Layers(first)[0].PrefabService.Solo.Value = true;
            Layers(second)[1].PrefabService.Solo.Value = true;
            filter.PrefabService.Solo.Value = true;

            rules.ClearAll();

            Assert.False(rules.IsAnyOn);
            Assert.False(Layers(first)[0].PrefabService.Solo.Value);
            Assert.False(Layers(second)[1].PrefabService.Solo.Value);
            Assert.False(filter.PrefabService.Solo.Value);
        }

        [Fact]
        public void ClearAll_AfterSolos_GivesTheVisibleIdsOfBefore()
        {
            var provider = TestServiceProviderFactory.Create();
            var project = provider.GetRequiredService<Project>();
            var processor = provider.GetRequiredService<VisibilityProcessor>();
            var first = AddComposition(project, 3);
            var second = AddComposition(project, 2);
            Layers(first)[2].PrefabService.Visibility.Value = true;
            var before = processor.VisibleIds.OrderBy(id => id).ToList();
            Layers(first)[0].PrefabService.Solo.Value = true;
            Layers(second)[0].PrefabService.Solo.Value = true;

            provider.GetRequiredService<SoloRules>().ClearAll();

            Assert.Equal(before, processor.VisibleIds.OrderBy(id => id));
        }

        [Fact]
        public void ClearAll_AHiddenLayer_StaysHidden()
        {
            var provider = TestServiceProviderFactory.Create();
            var layers = Layers(AddComposition(provider.GetRequiredService<Project>(), 2));
            layers[0].PrefabService.Visibility.Value = true;
            layers[0].PrefabService.Solo.Value = true;

            provider.GetRequiredService<SoloRules>().ClearAll();

            Assert.True(layers[0].PrefabService.Visibility.Value);
            Assert.False(layers[1].PrefabService.Visibility.Value);
            Assert.True(provider.GetRequiredService<VisibilityProcessor>().IsHidden(layers[0].ID));
        }

        [Fact]
        public void ClearAll_ASoloOnALayer_AddsNoUndoStep()
        {
            var provider = TestServiceProviderFactory.Create();
            var undoManager = provider.GetRequiredService<UndoManager>();
            var layers = Layers(AddComposition(provider.GetRequiredService<Project>(), 2));
            layers[0].PrefabService.Solo.Value = true;
            var stepCount = undoManager.StepCount;

            provider.GetRequiredService<SoloRules>().ClearAll();

            Assert.Equal(stepCount, undoManager.StepCount);
        }

        [Fact]
        public void GetRequiredService_OfSoloRules_GivesOneInstance()
        {
            var provider = TestServiceProviderFactory.Create();

            Assert.Same(provider.GetRequiredService<SoloRules>(), provider.GetRequiredService<SoloRules>());
        }
    }
}
