using CMiX.Core.Compositing;
using CMiX.Core.Engine.Lists;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Prefabs.Visibility;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Engine.Lists;

public class UpdateOrderProcessorTests
{
    // A prefab of no known kind. ControlFactory reads the Name of every prefab in the repository, so a test sets one.
    private sealed class ControlOfNoKnownKind : IPrefab
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public GenericValue<string> Name { get; init; }
        public GenericValue<bool> Hidden { get; init; }
        public GenericValue<bool> Solo { get; init; }
        public IControlModel ToModel() => throw new NotSupportedException();
        public void FromModel(IControlModel model) => throw new NotSupportedException();
    }

    [Fact]
    public void OrderedIds_ControlsOfEveryKind_FollowTheUpdateOrder()
    {
        var provider = TestServiceProviderFactory.Create();
        var processor = provider.GetRequiredService<UpdateOrderProcessor>();
        var repository = provider.GetRequiredService<ControlRepository>();
        var collectionManager = provider.GetRequiredService<CollectionManager>();
        var factory = provider.GetRequiredService<ControlFactory>();
        var project = provider.GetRequiredService<Project>();
        var composition = factory.Create(typeof(Composition));
        var layer = factory.Create(typeof(Layer));
        var entity = factory.Create(typeof(Entity));
        var camera = factory.Create(typeof(Camera));
        var texture = factory.Create(typeof(CheckerBoard));
        var modifier = factory.Create(typeof(AlphaModifier));
        var unknown = new ControlOfNoKnownKind { Name = provider.GetRequiredService<GenericValue<string>>() };
        repository.AddRoot(unknown);
        foreach (var control in new IControl[] { composition, layer, entity, camera, texture, modifier })
            repository.AddControl(control, collectionManager);

        var order = processor.OrderedIds.ToList();

        Assert.Equal(unknown.ID, order[0]);
        Assert.True(order.IndexOf(modifier.ID) < order.IndexOf(texture.ID));
        Assert.True(order.IndexOf(texture.ID) < order.IndexOf(entity.ID));
        Assert.True(order.IndexOf(texture.ID) < order.IndexOf(camera.ID));
        Assert.True(order.IndexOf(entity.ID) < order.IndexOf(layer.ID));
        Assert.True(order.IndexOf(camera.ID) < order.IndexOf(layer.ID));
        Assert.True(order.IndexOf(layer.ID) < order.IndexOf(composition.ID));
        Assert.True(order.IndexOf(composition.ID) < order.IndexOf(project.ID));
    }

    [Fact]
    public void OrderedIds_AModulator_UpdatesBeforeEveryModifier()
    {
        var provider = TestServiceProviderFactory.Create();
        var processor = provider.GetRequiredService<UpdateOrderProcessor>();
        var repository = provider.GetRequiredService<ControlRepository>();
        var collectionManager = provider.GetRequiredService<CollectionManager>();
        var factory = provider.GetRequiredService<ControlFactory>();
        var modifier = factory.Create(typeof(AlphaModifier));
        var modulator = factory.Create(typeof(LFOModulator));
        repository.AddControl(modifier, collectionManager);
        repository.AddControl(modulator, collectionManager);

        var order = processor.OrderedIds.ToList();

        Assert.True(order.IndexOf(modulator.ID) < order.IndexOf(modifier.ID));
    }

    [Fact]
    public void OrderedIds_AHiddenModulatorAndAModulatorMutedBySolo_KeepTheirPlace()
    {
        var provider = TestServiceProviderFactory.Create();
        var processor = provider.GetRequiredService<UpdateOrderProcessor>();
        var visibility = provider.GetRequiredService<VisibilityProcessor>();
        var repository = provider.GetRequiredService<ControlRepository>();
        var collectionManager = provider.GetRequiredService<CollectionManager>();
        var factory = provider.GetRequiredService<ControlFactory>();
        var modifier = factory.Create(typeof(AlphaModifier));
        var modulators = new[] { typeof(LFOModulator), typeof(CurveModulator) }
            .Select(type => (IModulator)factory.Create(type)).ToList();
        repository.AddControl(modifier, collectionManager);
        foreach (var modulator in modulators)
        {
            collectionManager.ManagerData.Items.Add(modulator);
            repository.AddControl(modulator, collectionManager);
        }
        var before = processor.OrderedIds;

        modulators[0].Hidden.Value = true;
        Assert.True(visibility.IsHidden(modulators[0].ID));
        Assert.Equal(before, processor.OrderedIds);

        modulators[0].Solo.Value = true;
        Assert.True(visibility.IsMutedBySolo(modulators[1].ID));
        Assert.Equal(before, processor.OrderedIds);
    }

    [Fact]
    public void OrderedIds_FullscreenQuad_UpdatesAfterItsTextureSources()
    {
        var provider = TestServiceProviderFactory.Create();
        var processor = provider.GetRequiredService<UpdateOrderProcessor>();
        var repository = provider.GetRequiredService<ControlRepository>();
        var collectionManager = provider.GetRequiredService<CollectionManager>();
        var factory = provider.GetRequiredService<ControlFactory>();
        var quad = factory.Create(typeof(FullscreenQuad));
        var texture = factory.Create(typeof(CheckerBoard));
        var layer = factory.Create(typeof(Layer));
        repository.AddControl(quad, collectionManager);
        repository.AddControl(texture, collectionManager);
        repository.AddControl(layer, collectionManager);

        var order = processor.OrderedIds.ToList();

        Assert.True(order.IndexOf(texture.ID) < order.IndexOf(quad.ID));
        Assert.True(order.IndexOf(quad.ID) < order.IndexOf(layer.ID));
    }

    [Fact]
    public void OrderedIds_TwoControlsOfOneKind_KeepTheOrderOfAdding()
    {
        var provider = TestServiceProviderFactory.Create();
        var processor = provider.GetRequiredService<UpdateOrderProcessor>();
        var repository = provider.GetRequiredService<ControlRepository>();
        var collectionManager = provider.GetRequiredService<CollectionManager>();
        var factory = provider.GetRequiredService<ControlFactory>();
        var first = factory.Create(typeof(Layer));
        var second = factory.Create(typeof(Layer));
        repository.AddControl(first, collectionManager);
        repository.AddControl(second, collectionManager);

        var order = processor.OrderedIds.ToList();

        Assert.True(order.IndexOf(first.ID) < order.IndexOf(second.ID));
    }

    [Fact]
    public void OrderedIds_AHiddenControl_LeavesTheListAndComesBack()
    {
        var provider = TestServiceProviderFactory.Create();
        var processor = provider.GetRequiredService<UpdateOrderProcessor>();
        var repository = provider.GetRequiredService<ControlRepository>();
        var collectionManager = provider.GetRequiredService<CollectionManager>();
        var layer = (Layer)provider.GetRequiredService<ControlFactory>().Create(typeof(Layer));
        layer.Hidden.Value = false;
        repository.AddControl(layer, collectionManager);
        Assert.Contains(layer.ID, processor.OrderedIds);

        layer.Hidden.Value = true;
        Assert.DoesNotContain(layer.ID, processor.OrderedIds);

        layer.Hidden.Value = false;
        Assert.Contains(layer.ID, processor.OrderedIds);
    }

    [Fact]
    public void OrderedIds_AControlRemoved_LeavesTheList()
    {
        var provider = TestServiceProviderFactory.Create();
        var processor = provider.GetRequiredService<UpdateOrderProcessor>();
        var repository = provider.GetRequiredService<ControlRepository>();
        var collectionManager = provider.GetRequiredService<CollectionManager>();
        var layer = (Layer)provider.GetRequiredService<ControlFactory>().Create(typeof(Layer));
        repository.AddControl(layer, collectionManager);

        repository.RemoveControl(layer, collectionManager);

        Assert.DoesNotContain(layer.ID, processor.OrderedIds);
    }

    [Fact]
    public void OrderedIds_AControlThatIsNoPrefab_IsNotInTheList()
    {
        var provider = TestServiceProviderFactory.Create();
        var processor = provider.GetRequiredService<UpdateOrderProcessor>();
        var project = provider.GetRequiredService<Project>();
        var registry = provider.GetRequiredService<RedisAddressRegistry>();

        registry.AddAddress();
        var address = registry.Addresses.Single();

        Assert.DoesNotContain(address.ID, processor.OrderedIds);
        Assert.Contains(project.ID, processor.OrderedIds);
    }
}
