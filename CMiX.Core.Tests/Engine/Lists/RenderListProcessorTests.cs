using CMiX.Core.Compositing;
using CMiX.Core.Engine.Lists;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Tests.Support;
using CMiX.Core.Tests.Texturing.Filters;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Engine.Lists;

public class RenderListProcessorTests
{
    private static (RenderListProcessor Processor, Project Project) Create()
    {
        var provider = TestServiceProviderFactory.Create();
        return (provider.GetRequiredService<RenderListProcessor>(), provider.GetRequiredService<Project>());
    }

    private static Composition AddComposition(Project project, int layerCount)
    {
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)project.CompositionManager.ManagerData.SelectedItem;
        for (var i = 0; i < layerCount; i++)
            composition.LayerManager.Edits.AddItem(typeof(Layer));

        return composition;
    }

    private static List<IControl> Layers(Composition composition) => composition.LayerManager.ManagerData.Items.ToList();

    [Fact]
    public void GetItemIds_ALayer_ListsEntitiesThenLights()
    {
        var (processor, project) = Create();
        var composition = AddComposition(project, 1);
        var layer = (Layer)Layers(composition)[0];
        layer.LightManager.Edits.AddItem(typeof(LightEntity));
        layer.CameraManager.Edits.AddItem(typeof(Camera));
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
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

        soloed.Solo.Value = true;
        Assert.Equal([soloed.ID], processor.GetVisibleIds(composition.LayerManager));

        soloed.Solo.Value = false;
        Assert.Equal(Layers(composition).Select(layer => layer.ID), processor.GetVisibleIds(composition.LayerManager));
    }

    [Fact]
    public void GetCameraIds_ALayer_ListsTheCamerasOnly()
    {
        var (processor, project) = Create();
        var composition = AddComposition(project, 1);
        var layer = (Layer)Layers(composition)[0];
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        layer.CameraManager.Edits.AddItem(typeof(Camera));
        layer.CameraManager.Edits.AddItem(typeof(Camera));

        Assert.Equal(layer.CameraManager.ManagerData.Items.Select(item => item.ID), processor.GetCameraIds(layer));
    }

    [Fact]
    public void GetCameraIds_AHiddenCamera_LeavesTheListAndComesBack()
    {
        var (processor, project) = Create();
        var composition = AddComposition(project, 1);
        var layer = (Layer)Layers(composition)[0];
        layer.CameraManager.Edits.AddItem(typeof(Camera));
        layer.CameraManager.Edits.AddItem(typeof(Camera));
        var cameras = layer.CameraManager.ManagerData.Items.ToList();
        var hidden = (IPrefab)cameras[0];

        hidden.Hidden.Value = true;
        Assert.Equal([cameras[1].ID], processor.GetCameraIds(layer));

        hidden.Hidden.Value = false;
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
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entities = layer.ModelEntityManager.ManagerData.Items.ToList();
        var hidden = (IPrefab)entities[0];

        hidden.Hidden.Value = true;
        Assert.Equal([entities[1].ID], processor.GetItemIds(layer));

        hidden.Hidden.Value = false;
        Assert.Equal(entities.Select(entity => entity.ID), processor.GetItemIds(layer));
    }

    [Fact]
    public void GetVisibleIds_ASceneHiddenTwice_LeavesItsStackAndComesBackWithOnlyWhatWasShown()
    {
        var (processor, project) = Create();
        var composition = AddComposition(project, 2);
        var layer = FirstLayer(composition);
        var other = Layers(composition)[1];
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        layer.LightManager.Edits.AddItem(typeof(LightEntity));
        layer.CameraManager.Edits.AddItem(typeof(Camera));
        layer.CameraManager.Edits.AddItem(typeof(Camera));
        var cameras = layer.CameraManager.ManagerData.Items.ToList();
        ((IPrefab)cameras[0]).Hidden.Value = true;
        var shownItems = layer.ModelEntityManager.ManagerData.Items
            .Concat(layer.LightManager.ManagerData.Items)
            .Select(item => item.ID)
            .ToList();

        for (var i = 0; i < 2; i++)
        {
            layer.Hidden.Value = true;
            Assert.Equal([other.ID], processor.GetVisibleIds(composition.LayerManager));

            layer.Hidden.Value = false;
            Assert.Equal([layer.ID, other.ID], processor.GetVisibleIds(composition.LayerManager));
            Assert.Equal(shownItems, processor.GetItemIds(layer));
            Assert.Equal([cameras[1].ID], processor.GetCameraIds(layer));
        }
    }

    [Fact]
    public void GetItemIds_ANullLayer_IsEmpty()
    {
        var (processor, _) = Create();

        Assert.Empty(processor.GetItemIds(null));
    }

    private static CheckerBoard AddSource(IServiceProvider provider, Composition composition)
    {
        var textureManager = provider.GetRequiredService<PrefabManager>();
        textureManager.Collection.Owner = composition;
        return AddSourceTo(textureManager);
    }

    [Fact]
    public void GetTextureSourceIds_ASourceOfTheComposition_IsListed()
    {
        var provider = TestServiceProviderFactory.Create();
        var processor = provider.GetRequiredService<RenderListProcessor>();
        var composition = AddComposition(provider.GetRequiredService<Project>(), 1);
        var source = AddSource(provider, composition);

        Assert.Equal([source.ID], processor.GetTextureSourceIds(composition.ID));
    }

    [Fact]
    public void GetTextureSourceIds_ASourceOfAnotherComposition_IsNotListed()
    {
        var provider = TestServiceProviderFactory.Create();
        var processor = provider.GetRequiredService<RenderListProcessor>();
        var project = provider.GetRequiredService<Project>();
        var first = AddComposition(project, 1);
        var second = AddComposition(project, 1);
        var source = AddSource(provider, first);

        Assert.Empty(processor.GetTextureSourceIds(second.ID));
        Assert.Equal([source.ID], processor.GetTextureSourceIds(first.ID));
    }

    [Fact]
    public void GetTextureSourceIds_AHiddenSource_LeavesTheListAndComesBack()
    {
        var provider = TestServiceProviderFactory.Create();
        var processor = provider.GetRequiredService<RenderListProcessor>();
        var composition = AddComposition(provider.GetRequiredService<Project>(), 1);
        var source = AddSource(provider, composition);

        source.Hidden.Value = true;
        Assert.Empty(processor.GetTextureSourceIds(composition.ID));

        source.Hidden.Value = false;
        Assert.Equal([source.ID], processor.GetTextureSourceIds(composition.ID));
    }

    [Fact]
    public void GetTextureSourceIds_ATextureInTwoCompositions_IsListedInBoth()
    {
        var (processor, project) = Create();
        var first = AddComposition(project, 1);
        var second = AddComposition(project, 1);
        var source = AddSourceTo(AddEntity(first).Texture.DiffuseTexture.TextureManager);

        AddEntity(second).Texture.DiffuseTexture.TextureManager.Edits.AddExistingItem(source);

        Assert.Equal([source.ID], processor.GetTextureSourceIds(first.ID));
        Assert.Equal([source.ID], processor.GetTextureSourceIds(second.ID));
    }

    [Fact]
    public void GetTextureSourceIds_AnEntityInTwoCompositions_IsListedInBoth()
    {
        var (processor, project) = Create();
        var first = AddComposition(project, 1);
        var second = AddComposition(project, 1);
        var entity = AddEntity(first);
        var source = AddSourceTo(entity.Texture.DiffuseTexture.TextureManager);

        FirstLayer(second).ModelEntityManager.Edits.AddExistingItem(entity);

        Assert.Equal([source.ID], processor.GetTextureSourceIds(first.ID));
        Assert.Equal([source.ID], processor.GetTextureSourceIds(second.ID));
    }

    [Fact]
    public void GetTextureSourceIds_AnEntityTakenOutOfTheSecond_StaysInTheFirst()
    {
        var (processor, project) = Create();
        var first = AddComposition(project, 1);
        var second = AddComposition(project, 1);
        var entity = AddEntity(first);
        var source = AddSourceTo(entity.Texture.DiffuseTexture.TextureManager);
        var secondEntities = FirstLayer(second).ModelEntityManager;
        secondEntities.Edits.AddExistingItem(entity);

        secondEntities.Edits.RemoveItem(entity);

        Assert.Equal([source.ID], processor.GetTextureSourceIds(first.ID));
        Assert.Empty(processor.GetTextureSourceIds(second.ID));
    }

    [Fact]
    public void GetTextureSourceIds_ARemovedEntity_LeavesTheListAndComesBackWithUndo()
    {
        var provider = TestServiceProviderFactory.Create();
        var processor = provider.GetRequiredService<RenderListProcessor>();
        var composition = AddComposition(provider.GetRequiredService<Project>(), 1);
        var entity = AddEntity(composition);
        var source = AddSourceTo(entity.Texture.DiffuseTexture.TextureManager);

        FirstLayer(composition).ModelEntityManager.Edits.RemoveItem(entity);
        Assert.Empty(processor.GetTextureSourceIds(composition.ID));

        provider.GetRequiredService<UndoManager>().Undo();
        Assert.Equal([source.ID], processor.GetTextureSourceIds(composition.ID));
    }

    [Fact]
    public void GetTextureSourceIds_ALayerMovedToAnotherComposition_FollowsIt()
    {
        var provider = TestServiceProviderFactory.Create();
        var processor = provider.GetRequiredService<RenderListProcessor>();
        var project = provider.GetRequiredService<Project>();
        var first = AddComposition(project, 1);
        var second = AddComposition(project, 1);
        var source = AddSourceTo(AddEntity(first).Texture.DiffuseTexture.TextureManager);

        second.LayerManager.Edits.MoveItemToManager(FirstLayer(first), first.LayerManager, 0);
        Assert.Empty(processor.GetTextureSourceIds(first.ID));
        Assert.Equal([source.ID], processor.GetTextureSourceIds(second.ID));

        provider.GetRequiredService<UndoManager>().Undo();
        Assert.Equal([source.ID], processor.GetTextureSourceIds(first.ID));
        Assert.Empty(processor.GetTextureSourceIds(second.ID));
    }

    // It finds a texture list that ItemIds does not reach.
    [Fact]
    public void GetTextureSourceIds_EveryItemKind_ListsEveryTexture()
    {
        var provider = TestServiceProviderFactory.Create();
        var processor = provider.GetRequiredService<RenderListProcessor>();
        var project = provider.GetRequiredService<Project>();
        ProjectWithEveryItem.Fill(project);
        var textures = provider.GetRequiredService<ControlRepository>().Textures.Select(texture => texture.ID).ToList();

        Assert.True(textures.Count > 30, $"Only {textures.Count} textures were found.");
        Assert.Equal(textures, processor.GetTextureSourceIds(project.CompositionManager.SelectedItem.ID));
    }

    [Fact]
    public void GetTextureSourceIds_AFilterInputOfATextureInTwoCompositions_FollowsTheTexture()
    {
        var (processor, project) = Create();
        var first = AddComposition(project, 1);
        var second = AddComposition(project, 1);
        var source = AddSourceTo(AddEntity(first).Texture.DiffuseTexture.TextureManager);
        source.TextureModifierManager.Edits.AddItem(typeof(Displace));
        var map = AddSourceTo(((Displace)source.TextureModifierManager.SelectedItem).MapSelector);
        var secondList = AddEntity(second).Texture.DiffuseTexture.TextureManager;

        secondList.Edits.AddExistingItem(source);
        Assert.Contains(map.ID, processor.GetTextureSourceIds(first.ID));
        Assert.Contains(map.ID, processor.GetTextureSourceIds(second.ID));

        secondList.Edits.RemoveItem(source);
        Assert.Contains(map.ID, processor.GetTextureSourceIds(first.ID));
        Assert.Empty(processor.GetTextureSourceIds(second.ID));
    }

    [Fact]
    public void GetTextureSourceIds_ATextureInAHiddenListAndAVisibleList_IsListed()
    {
        var (processor, project) = Create();
        var composition = AddComposition(project, 1);
        var hidden = AddEntity(composition).Texture.DiffuseTexture.TextureManager;
        var shown = AddEntity(composition).Texture.DiffuseTexture.TextureManager;
        var source = AddSourceTo(hidden);
        shown.Edits.AddExistingItem(source);

        hidden.Hidden.Value = true;
        Assert.Equal([source.ID], processor.GetTextureSourceIds(composition.ID));

        shown.Hidden.Value = true;
        Assert.Empty(processor.GetTextureSourceIds(composition.ID));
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

        Assert.Equal([first.ID, second.ID], processor.CompositionIds);

        project.CompositionManager.SelectedItem = first;

        Assert.Equal([first.ID, second.ID], processor.CompositionIds);
    }

    [Fact]
    public void CompositionIds_AHiddenComposition_LeavesTheListAndComesBack()
    {
        var (processor, project) = Create();
        var composition = AddComposition(project, 1);

        composition.Hidden.Value = true;
        Assert.Empty(processor.CompositionIds);

        composition.Hidden.Value = false;
        Assert.Equal([composition.ID], processor.CompositionIds);
    }

    [Fact]
    public void CompositionIds_ARootTextureAndARootFilter_AreNotListed()
    {
        var (processor, project) = Create();
        var composition = AddComposition(project, 1);
        project.CompositionManager.Edits.AddItem(typeof(CheckerBoard));
        project.CompositionManager.Edits.AddItem(typeof(Blur));

        Assert.Equal([composition.ID], processor.CompositionIds);
        Assert.Equal([composition.ID], processor.CompositionIds);
    }

    [Fact]
    public void CompositionIds_ACompositionThatHoldsATexture_IsNotListed()
    {
        var (processor, project) = Create();
        var composition = AddComposition(project, 1);
        var texture = AddSourceTo(composition.LayerManager);

        Assert.Empty(processor.CompositionIds);
        Assert.Empty(processor.CompositionIds);

        composition.LayerManager.Edits.RemoveItem(texture);
        Assert.Equal([composition.ID], processor.CompositionIds);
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

    private static Layer FirstLayer(Composition composition) => (Layer)Layers(composition)[0];

    private static Entity AddEntity(Composition composition)
    {
        var layer = FirstLayer(composition);
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        return (Entity)layer.ModelEntityManager.SelectedItem;
    }

    private static CheckerBoard AddSourceTo(PrefabManager manager)
    {
        manager.Edits.AddItem(typeof(CheckerBoard));
        return (CheckerBoard)manager.SelectedItem;
    }

    [Fact]
    public void GetVisibleIds_VisibleItems_AreListedInTheOrderOfTheList()
    {
        var (processor, project) = Create();
        var diffuse = AddEntity(AddComposition(project, 1)).Texture.DiffuseTexture;
        var first = AddSourceTo(diffuse.TextureManager);
        var second = AddSourceTo(diffuse.TextureManager);

        Assert.Equal([first.ID, second.ID], processor.GetVisibleIds(diffuse.TextureManager));
    }

    [Fact]
    public void GetVisibleIds_AHiddenItem_LeavesTheListAndComesBack()
    {
        var (processor, project) = Create();
        var diffuse = AddEntity(AddComposition(project, 1)).Texture.DiffuseTexture;
        var first = AddSourceTo(diffuse.TextureManager);
        var second = AddSourceTo(diffuse.TextureManager);

        first.Hidden.Value = true;
        Assert.Equal([second.ID], processor.GetVisibleIds(diffuse.TextureManager));

        first.Hidden.Value = false;
        Assert.Equal([first.ID, second.ID], processor.GetVisibleIds(diffuse.TextureManager));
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

    [Theory]
    [MemberData(nameof(TextureFilterBaseTests.FilterTypesWithSelectors), MemberType = typeof(TextureFilterBaseTests))]
    public void GetTextureSourceIds_ASourceInAFilterSelector_IsListed(Type filterType)
    {
        var (processor, project) = Create();
        var composition = AddComposition(project, 1);
        var layer = (Layer)Layers(composition)[0];
        layer.TextureModifierManager.Edits.AddItem(filterType);
        var filter = (TextureFilterBase)layer.TextureModifierManager.SelectedItem;

        foreach (var selector in filter.TextureSelectors)
        {
            var source = AddSourceTo(selector);

            Assert.Contains(source.ID, processor.GetTextureSourceIds(composition.ID));
        }
    }
}
