using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Processors;
using CMiX.Core.Texturing.Filters;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests
{
    public class VisibilityProcessorTests
    {
        private static (VisibilityProcessor processor, ControlRepository repository, CollectionManager collectionManager, ControlFactory factory) Create()
        {
            var provider = TestServiceProviderFactory.Create();
            var repository = provider.GetRequiredService<ControlRepository>();
            var collectionManager = provider.GetRequiredService<CollectionManager>();
            var factory = provider.GetRequiredService<ControlFactory>();
            return (new VisibilityProcessor(repository), repository, collectionManager, factory);
        }

        [Fact]
        public void VisibleIds_AControlAdded_ListsItWhenVisible()
        {
            var (processor, repository, collectionManager, factory) = Create();
            var layer = (Layer)factory.Create(typeof(Layer));
            layer.PrefabService.Visibility.Value = false;

            repository.AddControl(layer, collectionManager);

            Assert.Contains(layer.ID, processor.VisibleIds);
        }

        [Fact]
        public void VisibleIds_VisibilityTurnedOff_DropsTheControl()
        {
            var (processor, repository, collectionManager, factory) = Create();
            var layer = (Layer)factory.Create(typeof(Layer));
            layer.PrefabService.Visibility.Value = false;
            repository.AddControl(layer, collectionManager);

            layer.PrefabService.Visibility.Value = true;

            Assert.DoesNotContain(layer.ID, processor.VisibleIds);
            Assert.False(processor.IsVisible(layer.ID));
        }

        [Fact]
        public void VisibleIds_AControlRemoved_DropsTheControlAndStopsListening()
        {
            var (processor, repository, collectionManager, factory) = Create();
            var layer = (Layer)factory.Create(typeof(Layer));
            layer.PrefabService.Visibility.Value = false;
            repository.AddControl(layer, collectionManager);

            repository.RemoveControl(layer, collectionManager);
            layer.PrefabService.Visibility.Value = true;
            layer.PrefabService.Visibility.Value = false;

            Assert.DoesNotContain(layer.ID, processor.VisibleIds);
        }

        [Fact]
        public void VisibleIds_ControlsAlreadyInTheRepository_AreListedAtStart()
        {
            var provider = TestServiceProviderFactory.Create();
            var repository = provider.GetRequiredService<ControlRepository>();
            var collectionManager = provider.GetRequiredService<CollectionManager>();
            var layer = (Layer)provider.GetRequiredService<ControlFactory>().Create(typeof(Layer));
            layer.PrefabService.Visibility.Value = false;
            repository.AddControl(layer, collectionManager);

            var processor = new VisibilityProcessor(repository);

            Assert.Contains(layer.ID, processor.VisibleIds);
        }

        [Fact]
        public void VisibleIds_TwoLayers_OnlyTheVisibleOneIsListed()
        {
            var (processor, repository, collectionManager, factory) = Create();
            var shown = (Layer)factory.Create(typeof(Layer));
            var hidden = (Layer)factory.Create(typeof(Layer));
            shown.PrefabService.Visibility.Value = false;
            hidden.PrefabService.Visibility.Value = true;
            repository.AddControl(shown, collectionManager);
            repository.AddControl(hidden, collectionManager);

            Assert.Equal(new[] { shown.ID }, processor.VisibleIds);
        }

        [Fact]
        public void Service_IsRegisteredOnce_AndListsControlsAddedLater()
        {
            var provider = TestServiceProviderFactory.Create();
            var processor = provider.GetRequiredService<VisibilityProcessor>();
            var repository = provider.GetRequiredService<ControlRepository>();
            var collectionManager = provider.GetRequiredService<CollectionManager>();
            var layer = (Layer)provider.GetRequiredService<ControlFactory>().Create(typeof(Layer));
            layer.PrefabService.Visibility.Value = false;

            repository.AddControl(layer, collectionManager);

            Assert.Same(processor, provider.GetRequiredService<VisibilityProcessor>());
            Assert.Contains(layer.ID, processor.VisibleIds);
        }

        [Fact]
        public void IsHidden_ACrossedEye_IsTrueOnlyForTheHiddenControl()
        {
            var (processor, repository, collectionManager, factory) = Create();
            var shown = (Layer)factory.Create(typeof(Layer));
            var hidden = (Layer)factory.Create(typeof(Layer));
            shown.PrefabService.Visibility.Value = false;
            hidden.PrefabService.Visibility.Value = true;
            repository.AddControl(shown, collectionManager);
            repository.AddControl(hidden, collectionManager);

            Assert.True(processor.IsHidden(hidden.ID));
            Assert.False(processor.IsHidden(shown.ID));
        }

        [Fact]
        public void IsHidden_ANeverSeenId_IsFalse()
        {
            var (processor, _, _, _) = Create();

            Assert.False(processor.IsHidden(Guid.NewGuid()));
        }

        private static (VisibilityProcessor Processor, Project Project) CreateProject()
        {
            var provider = TestServiceProviderFactory.Create();
            return (provider.GetRequiredService<VisibilityProcessor>(), provider.GetRequiredService<Project>());
        }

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
        public void IsHidden_ASoloOnALayer_HidesTheOtherLayersOfItsComposition()
        {
            var (processor, project) = CreateProject();
            var layers = Layers(AddComposition(project, 3));

            layers[1].PrefabService.Solo.Value = true;

            Assert.True(processor.IsHidden(layers[0].ID));
            Assert.False(processor.IsHidden(layers[1].ID));
            Assert.True(processor.IsHidden(layers[2].ID));
            Assert.False(processor.IsVisible(layers[0].ID));
            Assert.True(processor.IsVisible(layers[1].ID));
            Assert.DoesNotContain(layers[0].ID, processor.VisibleIds);
            Assert.Contains(layers[1].ID, processor.VisibleIds);
            Assert.False(layers[0].PrefabService.Visibility.Value);
        }

        [Fact]
        public void IsHidden_ASoloOnALayer_KeepsTheLayersOfAnotherCompositionVisible()
        {
            var (processor, project) = CreateProject();
            var soloed = Layers(AddComposition(project, 2));
            var other = Layers(AddComposition(project, 2));

            soloed[0].PrefabService.Solo.Value = true;

            Assert.All(other, layer => Assert.False(processor.IsHidden(layer.ID)));
            Assert.All(other, layer => Assert.Contains(layer.ID, processor.VisibleIds));
        }

        [Fact]
        public void IsHidden_TwoSoloedLayers_KeepsBothVisible()
        {
            var (processor, project) = CreateProject();
            var layers = Layers(AddComposition(project, 3));

            layers[0].PrefabService.Solo.Value = true;
            layers[2].PrefabService.Solo.Value = true;

            Assert.False(processor.IsHidden(layers[0].ID));
            Assert.True(processor.IsHidden(layers[1].ID));
            Assert.False(processor.IsHidden(layers[2].ID));
        }

        [Fact]
        public void IsHidden_AHiddenSoloedLayer_StaysHidden()
        {
            var (processor, project) = CreateProject();
            var layers = Layers(AddComposition(project, 2));
            layers[0].PrefabService.Visibility.Value = true;

            layers[0].PrefabService.Solo.Value = true;

            Assert.True(processor.IsHidden(layers[0].ID));
            Assert.DoesNotContain(layers[0].ID, processor.VisibleIds);
        }

        [Fact]
        public void IsMutedBySolo_ASoloOnALayer_IsTrueOnlyForTheSiblingsThatAreNotSoloed()
        {
            var (processor, project) = CreateProject();
            var layers = Layers(AddComposition(project, 2));
            layers[1].PrefabService.Visibility.Value = true;

            layers[0].PrefabService.Solo.Value = true;

            Assert.False(processor.IsMutedBySolo(layers[0].ID));
            Assert.True(processor.IsMutedBySolo(layers[1].ID));
            Assert.False(processor.IsMutedBySolo(Guid.NewGuid()));
        }

        [Fact]
        public void VisibleIds_TheSoloCleared_AreAsBefore()
        {
            var (processor, project) = CreateProject();
            var layers = Layers(AddComposition(project, 3));
            layers[2].PrefabService.Visibility.Value = true;
            var before = processor.VisibleIds.OrderBy(id => id).ToList();

            layers[0].PrefabService.Solo.Value = true;
            layers[0].PrefabService.Solo.Value = false;

            Assert.Equal(before, processor.VisibleIds.OrderBy(id => id));
        }

        [Fact]
        public void IsHidden_ALayerAddedToAListWithASolo_IsHidden()
        {
            var (processor, project) = CreateProject();
            var composition = AddComposition(project, 2);
            Layers(composition)[0].PrefabService.Solo.Value = true;

            composition.LayerManager.AddItem(typeof(Layer));
            var added = Layers(composition)[2];

            Assert.True(processor.IsHidden(added.ID));
            Assert.DoesNotContain(added.ID, processor.VisibleIds);
        }

        [Fact]
        public void IsHidden_ASoloOnAFilter_HidesTheOtherFiltersAndNotTheLayers()
        {
            var (processor, project) = CreateProject();
            var composition = AddComposition(project, 2);
            composition.TextureModifierManager.AddItem(typeof(Blur));
            composition.TextureModifierManager.AddItem(typeof(Blur));
            var filters = composition.TextureModifierManager.ManagerData.Items.Cast<IPrefab>().ToList();

            filters[0].PrefabService.Solo.Value = true;

            Assert.False(processor.IsHidden(filters[0].ID));
            Assert.True(processor.IsHidden(filters[1].ID));
            Assert.All(Layers(composition), layer => Assert.False(processor.IsHidden(layer.ID)));
        }

        [Fact]
        public void Changed_ASoloChange_IsRaised()
        {
            var (processor, project) = CreateProject();
            var layers = Layers(AddComposition(project, 2));
            var raised = 0;
            processor.Changed += () => raised++;

            layers[0].PrefabService.Solo.Value = true;

            Assert.True(raised > 0);
        }
    }
}
