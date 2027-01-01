using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Factories;

// Names in the Blender style: Layer, Layer.001, Layer.002. New, numbered, typed, renamed and loaded names.
public class PrefabNamesTests
{
    private static (PrefabNames names, PrefabManager layers, ControlFactory factory) Create()
    {
        var provider = TestServiceProviderFactory.Create();
        var compositions = provider.GetRequiredService<PrefabManager>();
        compositions.Edits.AddItem(typeof(Composition));
        var layers = ((Composition)compositions.SelectedItem).LayerManager;
        layers.Edits.AddItem(typeof(Layer));
        return (provider.GetRequiredService<PrefabNames>(), layers, provider.GetRequiredService<ControlFactory>());
    }

    [Fact]
    public void UniqueName_OfAUsedName_AddsTheFirstFreeNumber()
    {
        var (names, _, _) = Create();

        Assert.Equal("Scene.001", names.UniqueName("Scene"));
    }

    [Fact]
    public void UniqueName_OfANumberedName_DropsTheOldNumber()
    {
        var (names, layers, _) = Create();
        layers.Edits.AddItem(typeof(Layer));

        Assert.Equal("Scene", ((Layer)layers.ManagerData.Items[0]).Name.Value);
        Assert.Equal("Scene.002", names.UniqueName("Scene.001"));
    }

    [Fact]
    public void UniqueName_OfANameTheUserTyped_AddsANumber()
    {
        var (names, _, _) = Create();

        Assert.Equal("Hero.001", names.UniqueName("Hero"));
    }

    [Fact]
    public void UniqueName_AfterARename_SeesTheNewName()
    {
        var (names, layers, _) = Create();
        ((Layer)layers.SelectedItem).Name.Value = "Hero.001";

        Assert.Equal("Hero.002", names.UniqueName("Hero"));
    }

    [Fact]
    public void FromModel_OfTwoEntitiesWithOneName_KeepsBothNamesAndNamesTheNextOneUniquely()
    {
        var provider = TestServiceProviderFactory.Create();
        var factory = provider.GetRequiredService<ControlFactory>();

        var layer = (Layer)factory.Create(typeof(Layer));
        var layerModel = (LayerModel)layer.ToModel();

        var entityModelA = (EntityModel)factory.Create(typeof(Entity)).ToModel();
        var entityModelB = (EntityModel)factory.Create(typeof(Entity)).ToModel();

        // The app never writes two equal names, but nothing stops a hand made file, so the load must keep them.
        entityModelA.Name = new GenericValueModel<string>("Entity");
        entityModelB.Name = new GenericValueModel<string>("Entity");

        layerModel.ModelEntityManager.ManagerData.Items.Add(entityModelA);
        layerModel.ModelEntityManager.ManagerData.Items.Add(entityModelB);

        layer.FromModel(layerModel);

        var loadedItems = layer.ModelEntityManager.ManagerData.Items.ToList();
        Assert.Equal(2, loadedItems.Count);
        Assert.All(loadedItems, item => Assert.Equal("Entity", ((IPrefab)item).Name.Value));

        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var newEntity = (IPrefab)layer.ModelEntityManager.SelectedItem;

        Assert.Equal("Entity.001", newEntity.Name.Value);
        Assert.DoesNotContain(loadedItems, item => ReferenceEquals(item, newEntity));
    }

    [Fact]
    public void UniqueName_OfANameOfALoadedItemInNoList_AddsANumber()
    {
        var (names, layers, factory) = Create();
        var model = (LayerModel)layers.SelectedItem.ToModel();
        model.Name = new GenericValueModel<string>("Hero.001");

        var loaded = (Layer)factory.Create(model);

        Assert.Equal("Hero.001", loaded.Name.Value);
        Assert.Equal("Hero.002", names.UniqueName("Hero.001"));
    }

    [Fact]
    public void Create_AGridPattern_NamesItAfterItsDisplayName()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

        var grid = (IPrefab)factory.Create(typeof(GridPattern));

        Assert.Equal("Grid", grid.Name.Value);
    }

    [Fact]
    public void NameControl_AfterARemoval_UsesTheFreeNameAgain()
    {
        var (_, layers, _) = Create();
        var first = (Layer)layers.SelectedItem;
        layers.Edits.AddItem(typeof(Layer));
        Assert.Equal("Scene", first.Name.Value);

        layers.Edits.RemoveItem(first);
        layers.Edits.AddItem(typeof(Layer));

        Assert.Equal("Scene", ((Layer)layers.SelectedItem).Name.Value);
    }

    [Fact]
    public void NameControl_OfTwoEqualModifiers_GivesBothTheSameName()
    {
        var provider = TestServiceProviderFactory.Create();
        var compositions = provider.GetRequiredService<PrefabManager>();
        compositions.Edits.AddItem(typeof(Composition));
        var modifiers = ((Composition)compositions.SelectedItem).ModifierManager;

        modifiers.Edits.AddItem(typeof(AlphaModifier));
        modifiers.Edits.AddItem(typeof(AlphaModifier));

        var names = modifiers.ManagerData.Items.Select(item => ((IPrefab)item).Name.Value);
        var expected = TypeDisplayName.DefaultNameOf(typeof(AlphaModifier));
        Assert.Equal([expected, expected], names);
    }

    // PrefabNames caches the names. A rename must clear that cache, or the next control gets a duplicate.
    [Fact]
    public void NameControl_StaysUnique_AfterAControlWasRenamed()
    {
        var provider = TestServiceProviderFactory.Create();
        var factory = provider.GetRequiredService<ControlFactory>();
        var repository = provider.GetRequiredService<ControlRepository>();
        var collectionManager = provider.GetRequiredService<CollectionManager>();

        var first = (IPrefab)factory.Create(typeof(CheckerBoard));
        repository.AddControl((IControl)first, collectionManager);
        var second = (IPrefab)factory.Create(typeof(CheckerBoard));
        repository.AddControl((IControl)second, collectionManager);

        Assert.Equal("Checker Board", first.Name.Value);
        Assert.Equal("Checker Board.001", second.Name.Value);

        second.Name.Value = "Checker Board.002";

        var third = (IPrefab)factory.Create(typeof(CheckerBoard));
        repository.AddControl((IControl)third, collectionManager);

        Assert.Equal("Checker Board.001", third.Name.Value);
    }

    [Fact]
    public void AddItem_AfterALoadFromAFile_GivesANameUniqueAgainstTheLoadedOnes()
    {
        using var temp = TempFolder.Create("uniquename");
        var source = TestServiceProviderFactory.Create();
        var sourceProject = source.GetRequiredService<Project>();

        sourceProject.CompositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)sourceProject.CompositionManager.SelectedItem;
        composition.LayerManager.Edits.AddItem(typeof(Layer));

        var path = Path.Combine(temp.Path, "unique.cmix");
        ProjectSerializer.Save((ProjectModel)sourceProject.ToModel(), path);
        var loadedModel = ProjectSerializer.Load(path);
        var compositionModel = (CompositionModel)loadedModel.CompositionManager.ManagerData.Items[0];

        var target = TestServiceProviderFactory.Create();
        var targetProject = target.GetRequiredService<Project>();
        targetProject.CompositionManager.AddItemFromModel(compositionModel);

        var loadedComposition = (Composition)targetProject.CompositionManager.SelectedItem;
        Assert.Equal("Scene", ((Layer)loadedComposition.LayerManager.ManagerData.Items[0]).Name.Value);

        loadedComposition.LayerManager.Edits.AddItem(typeof(Layer));
        var addedLayer = (Layer)loadedComposition.LayerManager.SelectedItem;

        Assert.Equal("Scene.001", addedLayer.Name.Value);
    }
}
