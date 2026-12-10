// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.CompilerServices;
using CMiX.Core.Animations;
using CMiX.Core.Compositing;
using CMiX.Core.DependencyInjection;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Core.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests
{
    // Each item has its own scope. It ends the scope when the last list lets it go.
    public class ItemScopeTests
    {
        private static Layer LayerWithAnEntity(IServiceProvider provider)
        {
            var layer = (Layer)provider.GetRequiredService<ControlFactory>().Create(typeof(Layer));
            layer.ModelEntityManager.AddItem(typeof(Entity));
            layer.TextureModifierManager.AddItem(typeof(Blur));
            return layer;
        }

        [Fact]
        public void Release_OfAnItem_EndsItsParts()
        {
            var layer = LayerWithAnEntity(TestServiceProviderFactory.Create());

            layer.Release();

            Assert.Empty(layer.ModelEntityManager.ManagerData.Items);
            Assert.Empty(layer.TextureModifierManager.ManagerData.Items);
        }

        [Fact]
        public void Release_Twice_DoesNothingMore()
        {
            var provider = TestServiceProviderFactory.Create();
            var sender = new RecordingMessageSender();
            provider.GetRequiredService<ControlMessenger>().Register(sender);
            var layer = LayerWithAnEntity(provider);
            layer.Release();
            var sentBefore = sender.Sent.Count();

            layer.Release();

            Assert.Equal(sentBefore, sender.Sent.Count());
            Assert.Empty(layer.ModelEntityManager.ManagerData.Items);
        }

        [Fact]
        public void Release_OfABeatModulator_DetachesFromTheMasterBeat()
        {
            var provider = TestServiceProviderFactory.Create();
            var masterBeat = provider.GetRequiredService<MasterBeat>();
            var modulator = (BeatLFOModulator)provider.GetRequiredService<ControlFactory>().Create(typeof(BeatLFOModulator));
            var changes = 0;
            modulator.PropertyChanged += (_, _) => changes++;
            masterBeat.BPM = 90f;
            Assert.NotEqual(0, changes);

            modulator.Release();
            changes = 0;
            masterBeat.BPM = 140f;

            Assert.Equal(0, changes);
        }

        [Fact]
        public void RemoveItem_OfASharedItem_KeepsItsPartsAlive()
        {
            var provider = TestServiceProviderFactory.Create();
            var undoManager = provider.GetRequiredService<UndoManager>();
            var first = provider.GetRequiredService<PrefabManager>();
            var second = provider.GetRequiredService<PrefabManager>();
            first.AddItem(typeof(Entity));
            var entity = (Entity)first.SelectedItem;
            entity.ModifierManager.AddItem(typeof(ScaleModifier));
            second.AddExistingItem(entity);

            first.RemoveItem(entity);
            undoManager.Clear();
            Assert.Single(entity.ModifierManager.ManagerData.Items);

            second.RemoveItem(entity);
            undoManager.Clear();
            Assert.Empty(entity.ModifierManager.ManagerData.Items);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference AddAndRemoveALayer(IServiceProvider provider, PrefabManager manager)
        {
            var layer = LayerWithAnEntity(provider);
            manager.AddExistingItem(layer);
            manager.RemoveItem(layer);
            provider.GetRequiredService<UndoManager>().Clear();
            return new WeakReference(layer);
        }

        [Fact]
        public void RemoveItem_ThenClearUndo_LetsTheLayerLeaveTheMemory()
        {
            var provider = TestServiceProviderFactory.Create();
            var manager = provider.GetRequiredService<PrefabManager>();

            var layer = AddAndRemoveALayer(provider, manager);
            GarbageCollection.Collect();

            Assert.False(layer.IsAlive);
            GC.KeepAlive(provider);
            GC.KeepAlive(manager);
        }

        private sealed class EmptyUndoCommand : IUndoCommand
        {
            public void Execute() { }
            public void Undo() { }
        }

        [Fact]
        public void Undo_OfARemoveWhoseAddLeftTheStack_BringsBackTheWholeLayer()
        {
            var provider = TestServiceProviderFactory.Create();
            var undoManager = provider.GetRequiredService<UndoManager>();
            var manager = provider.GetRequiredService<PrefabManager>();
            manager.AddItem(typeof(Layer));
            var layer = (Layer)manager.SelectedItem;
            layer.ModelEntityManager.AddItem(typeof(Entity));
            manager.RemoveItem(layer);
            for (var i = 0; i < UndoManager.MaxSteps - 1; i++)
                undoManager.Push(new EmptyUndoCommand());

            while (undoManager.CanUndo)
                undoManager.Undo();

            Assert.Same(layer, Assert.Single(manager.ManagerData.Items));
            Assert.Single(layer.ModelEntityManager.ManagerData.Items);
        }

        private static ProjectModel ModelWithEveryItem()
        {
            var project = TestServiceProviderFactory.Create().GetRequiredService<Project>();
            ProjectWithEveryItem.Fill(project);
            return (ProjectModel)project.ToModel();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static List<(string Type, WeakReference Item)> ApplyAndTakeItems(IServiceProvider provider, ProjectModel model)
        {
            provider.GetRequiredService<ISyncTarget>().ApplySnapshot(model);
            return provider.GetRequiredService<ControlRepository>().Controls
                .Where(control => control is not Project)
                .Select(control => (control.GetType().Name, new WeakReference(control)))
                .ToList();
        }

        [Fact]
        public void ApplySnapshot_TenTimes_KeepsNoOldItem()
        {
            var provider = TestServiceProviderFactory.Create();
            var model = ModelWithEveryItem();

            var oldItems = Enumerable.Range(0, 9).SelectMany(_ => ApplyAndTakeItems(provider, model)).ToList();
            ApplyAndTakeItems(provider, model);
            GarbageCollection.Collect();

            Assert.NotEmpty(oldItems);
            Assert.Empty(oldItems.Where(old => old.Item.IsAlive).Select(old => old.Type));
            GC.KeepAlive(provider);
        }

        // The disposable types that the container builds for this type. A singleton belongs to the root, so it does not count.
        private static IEnumerable<Type> DisposablePartsOf(Type type, IServiceCollection services)
        {
            if (typeof(IDisposable).IsAssignableFrom(type))
                yield return type;

            foreach (var parameter in type.GetConstructors().SelectMany(constructor => constructor.GetParameters()))
            {
                var part = parameter.ParameterType;
                var key = part.IsGenericType ? part.GetGenericTypeDefinition() : part;
                var descriptor = services.LastOrDefault(service => service.ServiceType == part || service.ServiceType == key);
                if (descriptor is not { Lifetime: ServiceLifetime.Transient }) continue;

                foreach (var disposable in DisposablePartsOf(part.IsInterface ? descriptor.ImplementationType : part, services))
                    yield return disposable;
            }
        }

        [Fact]
        public void Create_OfAControlThatIsNoItem_HoldsNoDisposablePart()
        {
            var services = new ServiceCollection().AddCMiXCore();
            var types = ProjectWithEveryItem.ItemTypes.Where(type => !typeof(Item).IsAssignableFrom(type)).Append(typeof(OutputMapping));

            Assert.Empty(types.SelectMany(type => DisposablePartsOf(type, services)));
            Assert.Contains(typeof(PrefabManager), DisposablePartsOf(typeof(Layer), services));
        }

        [Fact]
        public void Create_OfAModelWithABadPart_LeavesNoItem()
        {
            var provider = TestServiceProviderFactory.Create();
            var model = (LayerModel)LayerWithAnEntity(provider).ToModel();
            model.ModelEntityManager.ManagerData.Items.Add(null);
            var target = TestServiceProviderFactory.Create();

            Assert.ThrowsAny<Exception>(() => target.GetRequiredService<ControlFactory>().Create(model));

            Assert.Empty(target.GetRequiredService<ControlRepository>().Controls);
        }

        [Fact]
        public void Create_ThatFails_EndsTheScope()
        {
            FakeDisposable part = null;
            var provider = TestServiceProviderFactory.Create(services =>
            {
                services.AddTransient<FakeDisposable>();
                services.AddTransient<CheckerBoard>(scope =>
                {
                    part = scope.GetRequiredService<FakeDisposable>();
                    throw new InvalidOperationException();
                });
            });

            Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<ControlFactory>().Create(typeof(CheckerBoard)));

            Assert.True(part.IsDisposed);
        }
    }
}
