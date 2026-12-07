using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Processors;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests
{
    public class RenderListProcessorTests
    {
        private static (RenderListProcessor Processor, Project Project) Create()
        {
            var provider = TestServiceProviderFactory.Create();
            return (provider.GetRequiredService<RenderListProcessor>(), provider.GetRequiredService<Project>());
        }

        private static Composition AddComposition(Project project, int layerCount)
        {
            project.CompositionManager.AddItem(typeof(Composition));
            var composition = (Composition)project.CompositionManager.ManagerData.SelectedItem;
            for (var i = 0; i < layerCount; i++)
                composition.LayerManager.AddItem(typeof(Layer));

            return composition;
        }

        private static List<IControl> Layers(Composition composition) => composition.LayerManager.ManagerData.Items.ToList();

        [Fact]
        public void GetItemIds_ALayer_ListsEntitiesThenLights()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);
            var layer = (Layer)Layers(composition)[0];
            layer.LightManager.AddItem(typeof(LightEntity));
            layer.CameraManager.AddItem(typeof(Camera));
            layer.ModelEntityManager.AddItem(typeof(Entity));
            var expected = layer.ModelEntityManager.ManagerData.Items
                .Concat(layer.LightManager.ManagerData.Items)
                .Select(item => item.ID);

            Assert.Equal(expected, processor.GetItemIds(layer));
        }

        [Fact]
        public void GetVisibleIds_ASoloOnALayer_ListsOnlyTheSoloedLayer()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 3);
            var soloed = (IPrefab)Layers(composition)[1];

            soloed.PrefabService.Solo.Value = true;
            Assert.Equal(new[] { soloed.ID }, processor.GetVisibleIds(composition.LayerManager));

            soloed.PrefabService.Solo.Value = false;
            Assert.Equal(Layers(composition).Select(layer => layer.ID), processor.GetVisibleIds(composition.LayerManager));
        }

        [Fact]
        public void GetCameraIds_ALayer_ListsTheCamerasOnly()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);
            var layer = (Layer)Layers(composition)[0];
            layer.ModelEntityManager.AddItem(typeof(Entity));
            layer.CameraManager.AddItem(typeof(Camera));
            layer.CameraManager.AddItem(typeof(Camera));

            Assert.Equal(layer.CameraManager.ManagerData.Items.Select(item => item.ID), processor.GetCameraIds(layer));
        }

        [Fact]
        public void GetCameraIds_AHiddenCamera_LeavesTheListAndComesBack()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);
            var layer = (Layer)Layers(composition)[0];
            layer.CameraManager.AddItem(typeof(Camera));
            layer.CameraManager.AddItem(typeof(Camera));
            var cameras = layer.CameraManager.ManagerData.Items.ToList();
            var hidden = (IPrefab)cameras[0];

            hidden.PrefabService.Visibility.Value = true;
            Assert.Equal(new[] { cameras[1].ID }, processor.GetCameraIds(layer));

            hidden.PrefabService.Visibility.Value = false;
            Assert.Equal(cameras.Select(camera => camera.ID), processor.GetCameraIds(layer));
        }

        [Fact]
        public void GetCameraIds_ANullLayer_IsEmpty()
        {
            var (processor, _) = Create();

            Assert.Empty(processor.GetCameraIds(null));
        }

        [Fact]
        public void GetItemIds_AHiddenEntity_LeavesTheListAndComesBack()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);
            var layer = (Layer)Layers(composition)[0];
            layer.ModelEntityManager.AddItem(typeof(Entity));
            layer.ModelEntityManager.AddItem(typeof(Entity));
            var entities = layer.ModelEntityManager.ManagerData.Items.ToList();
            var hidden = (IPrefab)entities[0];

            hidden.PrefabService.Visibility.Value = true;
            Assert.Equal(new[] { entities[1].ID }, processor.GetItemIds(layer));

            hidden.PrefabService.Visibility.Value = false;
            Assert.Equal(entities.Select(entity => entity.ID), processor.GetItemIds(layer));
        }

        [Fact]
        public void GetItemIds_NothingChanged_GivesTheSameArray()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);
            var layer = (Layer)Layers(composition)[0];
            layer.ModelEntityManager.AddItem(typeof(Entity));

            Assert.Same(processor.GetItemIds(layer), processor.GetItemIds(layer));
        }

        [Fact]
        public void GetItemIds_ANullLayer_IsEmpty()
        {
            var (processor, _) = Create();

            Assert.Empty(processor.GetItemIds(null));
        }

        private static CheckerBoard AddSource(IServiceProvider provider, Guid compositionId)
        {
            var textureManager = provider.GetRequiredService<PrefabManager>();
            textureManager.AddItem(typeof(CheckerBoard));
            var source = (CheckerBoard)textureManager.SelectedItem;
            source.CompositionID = compositionId;
            return source;
        }

        [Fact]
        public void GetTextureSourceIds_ASourceOfTheComposition_IsListed()
        {
            var provider = TestServiceProviderFactory.Create();
            var processor = provider.GetRequiredService<RenderListProcessor>();
            var composition = AddComposition(provider.GetRequiredService<Project>(), 1);
            var source = AddSource(provider, composition.ID);

            Assert.Equal(new[] { source.ID }, processor.GetTextureSourceIds(composition.ID));
        }

        [Fact]
        public void GetTextureSourceIds_ASourceOfAnotherComposition_IsNotListed()
        {
            var provider = TestServiceProviderFactory.Create();
            var processor = provider.GetRequiredService<RenderListProcessor>();
            var project = provider.GetRequiredService<Project>();
            var first = AddComposition(project, 1);
            var second = AddComposition(project, 1);
            var source = AddSource(provider, first.ID);

            Assert.Empty(processor.GetTextureSourceIds(second.ID));
            Assert.Equal(new[] { source.ID }, processor.GetTextureSourceIds(first.ID));
        }

        [Fact]
        public void GetTextureSourceIds_AHiddenSource_LeavesTheListAndComesBack()
        {
            var provider = TestServiceProviderFactory.Create();
            var processor = provider.GetRequiredService<RenderListProcessor>();
            var composition = AddComposition(provider.GetRequiredService<Project>(), 1);
            var source = AddSource(provider, composition.ID);

            source.PrefabService.Visibility.Value = true;
            Assert.Empty(processor.GetTextureSourceIds(composition.ID));

            source.PrefabService.Visibility.Value = false;
            Assert.Equal(new[] { source.ID }, processor.GetTextureSourceIds(composition.ID));
        }

        [Fact]
        public void CompositionIds_NoComposition_IsEmpty()
        {
            var (processor, _) = Create();

            Assert.Empty(processor.CompositionIds);
        }

        [Fact]
        public void CompositionIds_TwoCompositions_ListsBothInTheOrderOfTheList()
        {
            var (processor, project) = Create();
            var first = AddComposition(project, 1);
            var second = AddComposition(project, 1);

            Assert.Equal(new[] { first.ID, second.ID }, processor.CompositionIds);

            project.CompositionManager.SelectedItem = first;

            Assert.Equal(new[] { first.ID, second.ID }, processor.CompositionIds);
        }

        [Fact]
        public void CompositionIds_AHiddenComposition_LeavesTheListAndComesBack()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);

            composition.PrefabService.Visibility.Value = true;
            Assert.Empty(processor.CompositionIds);

            composition.PrefabService.Visibility.Value = false;
            Assert.Equal(new[] { composition.ID }, processor.CompositionIds);
        }

        [Fact]
        public void ProjectId_TheProject_IsFoundInTheRepository()
        {
            var provider = TestServiceProviderFactory.Create();
            var processor = provider.GetRequiredService<RenderListProcessor>();
            var project = provider.GetRequiredService<Project>();
            var repository = provider.GetRequiredService<ControlRepository>();

            Assert.Same(project, repository.GetControl(processor.ProjectId));
        }

        [Fact]
        public void SelectedCompositionId_NoComposition_IsEmpty()
        {
            var (processor, _) = Create();

            Assert.Equal(Guid.Empty, processor.SelectedCompositionId);
        }

        [Fact]
        public void SelectedCompositionId_TwoCompositions_FollowsTheSelection()
        {
            var (processor, project) = Create();
            var first = AddComposition(project, 1);
            var second = AddComposition(project, 1);
            Assert.Equal(second.ID, processor.SelectedCompositionId);

            project.CompositionManager.SelectedItem = first;

            Assert.Equal(first.ID, processor.SelectedCompositionId);
        }

        private static Entity AddEntity(Composition composition)
        {
            var layer = (Layer)Layers(composition)[0];
            layer.ModelEntityManager.AddItem(typeof(Entity));
            return (Entity)layer.ModelEntityManager.SelectedItem;
        }

        private static CheckerBoard AddSourceTo(PrefabManager manager)
        {
            manager.AddItem(typeof(CheckerBoard));
            return (CheckerBoard)manager.SelectedItem;
        }

        [Fact]
        public void GetVisibleIds_VisibleItems_AreListedInTheOrderOfTheList()
        {
            var (processor, project) = Create();
            var diffuse = AddEntity(AddComposition(project, 1)).Texture.DiffuseTexture;
            var first = AddSourceTo(diffuse.TextureManager);
            var second = AddSourceTo(diffuse.TextureManager);

            Assert.Equal(new[] { first.ID, second.ID }, processor.GetVisibleIds(diffuse.TextureManager));
        }

        [Fact]
        public void GetVisibleIds_AHiddenItem_LeavesTheListAndComesBack()
        {
            var (processor, project) = Create();
            var diffuse = AddEntity(AddComposition(project, 1)).Texture.DiffuseTexture;
            var first = AddSourceTo(diffuse.TextureManager);
            var second = AddSourceTo(diffuse.TextureManager);

            first.PrefabService.Visibility.Value = true;
            Assert.Equal(new[] { second.ID }, processor.GetVisibleIds(diffuse.TextureManager));

            first.PrefabService.Visibility.Value = false;
            Assert.Equal(new[] { first.ID, second.ID }, processor.GetVisibleIds(diffuse.TextureManager));
        }

        [Fact]
        public void GetVisibleIds_ANullList_IsEmpty()
        {
            var (processor, _) = Create();

            Assert.Empty(processor.GetVisibleIds(null));
        }

        [Fact]
        public void GetTextureSourceIds_ASourceInTheMeshDisplacementSlot_IsListed()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);
            var entity = AddEntity(composition);

            var source = AddSourceTo(entity.Mesh.DisplacementTextureManager);

            Assert.Contains(source.ID, processor.GetTextureSourceIds(composition.ID));
        }

        [Fact]
        public void GetTextureSourceIds_ASourceInTheMeshExplodeSlot_IsListed()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);
            var entity = AddEntity(composition);

            var source = AddSourceTo(entity.Mesh.ExplodeTriangleTextureManager);

            Assert.Contains(source.ID, processor.GetTextureSourceIds(composition.ID));
        }

        [Fact]
        public void GetTextureSourceIds_ASourceInADisplaceFilter_IsListed()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);
            var layer = (Layer)Layers(composition)[0];
            layer.TextureModifierManager.AddItem(typeof(Displace));
            var displace = (Displace)layer.TextureModifierManager.SelectedItem;

            var source = AddSourceTo(displace.TextureSelector);

            Assert.Contains(source.ID, processor.GetTextureSourceIds(composition.ID));
        }

        [Fact]
        public void GetTextureSourceIds_ASourceInASiftHSVFilter_IsListed()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);
            var layer = (Layer)Layers(composition)[0];
            layer.TextureModifierManager.AddItem(typeof(SiftHSV));
            var siftHSV = (SiftHSV)layer.TextureModifierManager.SelectedItem;

            var match = AddSourceTo(siftHSV.MatchTextureSelector);
            var other = AddSourceTo(siftHSV.OtherTextureSelector);

            Assert.Contains(match.ID, processor.GetTextureSourceIds(composition.ID));
            Assert.Contains(other.ID, processor.GetTextureSourceIds(composition.ID));
        }

        [Fact]
        public void GetTextureSourceIds_ASourceInAMapColor2DFilter_IsListed()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);
            var layer = (Layer)Layers(composition)[0];
            layer.TextureModifierManager.AddItem(typeof(MapColor2D));
            var mapColor2D = (MapColor2D)layer.TextureModifierManager.SelectedItem;

            var map = AddSourceTo(mapColor2D.MapTextureSelector);

            Assert.Contains(map.ID, processor.GetTextureSourceIds(composition.ID));
        }

        [Fact]
        public void GetTextureSourceIds_ASourceInAColorEncoderLUTZFilter_IsListed()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);
            var layer = (Layer)Layers(composition)[0];
            layer.TextureModifierManager.AddItem(typeof(ColorEncoderLUTZ));
            var colorEncoderLUTZ = (ColorEncoderLUTZ)layer.TextureModifierManager.SelectedItem;

            var lut = AddSourceTo(colorEncoderLUTZ.LutSelector);

            Assert.Contains(lut.ID, processor.GetTextureSourceIds(composition.ID));
        }

        [Fact]
        public void GetTextureSourceIds_ASourceInABackgroundSubtractionFilter_IsListed()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);
            var layer = (Layer)Layers(composition)[0];
            layer.TextureModifierManager.AddItem(typeof(BackgroundSubtraction));
            var backgroundSubtraction = (BackgroundSubtraction)layer.TextureModifierManager.SelectedItem;

            var background = AddSourceTo(backgroundSubtraction.BackgroundSelector);

            Assert.Contains(background.ID, processor.GetTextureSourceIds(composition.ID));
        }

        [Fact]
        public void GetTextureSourceIds_ASourceInAnEmbossFilter_IsListed()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);
            var layer = (Layer)Layers(composition)[0];
            layer.TextureModifierManager.AddItem(typeof(Emboss));
            var emboss = (Emboss)layer.TextureModifierManager.SelectedItem;

            var heightMap = AddSourceTo(emboss.HeightMapSelector);

            Assert.Contains(heightMap.ID, processor.GetTextureSourceIds(composition.ID));
        }

        [Fact]
        public void GetTextureSourceIds_ASourceInAKaleidoscopeFilter_IsListed()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);
            var layer = (Layer)Layers(composition)[0];
            layer.TextureModifierManager.AddItem(typeof(Kaleidoscope));
            var kaleidoscope = (Kaleidoscope)layer.TextureModifierManager.SelectedItem;

            var map = AddSourceTo(kaleidoscope.MapSelector);

            Assert.Contains(map.ID, processor.GetTextureSourceIds(composition.ID));
        }

        [Fact]
        public void GetTextureSourceIds_ASourceInAFrostFilter_IsListed()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);
            var layer = (Layer)Layers(composition)[0];
            layer.TextureModifierManager.AddItem(typeof(Frost));
            var frost = (Frost)layer.TextureModifierManager.SelectedItem;

            var noiseMap = AddSourceTo(frost.NoiseMapSelector);

            Assert.Contains(noiseMap.ID, processor.GetTextureSourceIds(composition.ID));
        }

        [Fact]
        public void GetTextureSourceIds_ASourceInAHatchFromTextureFilter_IsListed()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);
            var layer = (Layer)Layers(composition)[0];
            layer.TextureModifierManager.AddItem(typeof(HatchFromTexture));
            var hatchFromTexture = (HatchFromTexture)layer.TextureModifierManager.SelectedItem;

            var hatch = AddSourceTo(hatchFromTexture.HatchSelector);

            Assert.Contains(hatch.ID, processor.GetTextureSourceIds(composition.ID));
        }

        [Fact]
        public void GetTextureSourceIds_ASourceInAMotionFilter_IsListed()
        {
            var (processor, project) = Create();
            var composition = AddComposition(project, 1);
            var layer = (Layer)Layers(composition)[0];
            layer.TextureModifierManager.AddItem(typeof(Motion));
            var motion = (Motion)layer.TextureModifierManager.SelectedItem;

            var flowMap = AddSourceTo(motion.FlowMapSelector);

            Assert.Contains(flowMap.ID, processor.GetTextureSourceIds(composition.ID));
        }
    }
}
