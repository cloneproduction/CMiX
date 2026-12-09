// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests
{
    // ApplyFrom changes the modulator list of a live filter to the items of a model, as undo steps that go on the wire.
    public class PrefabManagerTests
    {
        private sealed class Scene
        {
            public PrefabManager Manager { get; init; } = null!;
            public UndoManager Undo { get; init; } = null!;
            public RecordingMessageSender Sent { get; init; } = null!;
            public List<IControl> Items { get; init; } = null!;
            public PrefabManagerModel Model { get; init; } = null!;
        }

        private static Scene ThresholdWith(Type[] liveTypes, Type[] modelTypes)
        {
            var provider = TestServiceProviderFactory.Create();
            var factory = provider.GetRequiredService<ControlFactory>();
            var live = (Threshold)factory.Create(typeof(Threshold));
            foreach (var type in liveTypes)
                live.ModulatorManager.AddItem(type);

            var source = (Threshold)factory.Create(typeof(Threshold));
            foreach (var type in modelTypes)
                source.ModulatorManager.AddItem(type);
            var model = ControlCloner.CloneWithNewGuids((PrefabManagerModel)source.ModulatorManager.ToModel());

            var recorder = new RecordingMessageSender();
            provider.GetRequiredService<ControlMessenger>().Register(recorder);
            var undo = provider.GetRequiredService<UndoManager>();
            undo.Clear();
            return new Scene
            {
                Manager = live.ModulatorManager,
                Undo = undo,
                Sent = recorder,
                Items = live.ModulatorManager.ManagerData.Items.ToList(),
                Model = model,
            };
        }

        private static Scene ThresholdWithAAndBAndAModelWithC() =>
            ThresholdWith(new[] { typeof(LFOModulator), typeof(RandomModulator) }, new[] { typeof(BeatStepModulator) });

        [Fact]
        public void ApplyFrom_AListWithTwoItemsAndAModelWithOne_EndsWithTheItemOfTheModelOnly()
        {
            var scene = ThresholdWithAAndBAndAModelWithC();

            scene.Manager.ApplyFrom(scene.Model);

            var item = Assert.Single(scene.Manager.ManagerData.Items);
            Assert.IsType<BeatStepModulator>(item);
            Assert.Equal(scene.Model.ManagerData.Items[0].ID, item.ID);
        }

        [Fact]
        public void ApplyFrom_AListWithTwoItemsAndAModelWithOne_SendsTwoRemovesAndOneAdd()
        {
            var scene = ThresholdWithAAndBAndAModelWithC();

            scene.Manager.ApplyFrom(scene.Model);

            var listMessages = scene.Sent.Sent.OfType<IListMessage>().ToList();
            Assert.Equal(3, listMessages.Count);
            var removed = listMessages.OfType<MessageRemoveItem>().Select(m => m.ModelID).ToList();
            Assert.Equal(scene.Items.Select(i => i.ID), removed);
            var add = Assert.Single(listMessages.OfType<MessageAddItem>());
            Assert.Equal(scene.Model.ManagerData.Items[0].ID, add.Model.ID);
        }

        [Fact]
        public void Undo_OfAnApplyInsideOneCapture_GivesBackTheOldItemsAndRedoGivesTheNewItem()
        {
            var scene = ThresholdWithAAndBAndAModelWithC();
            using (scene.Undo.Capture())
                scene.Manager.ApplyFrom(scene.Model);
            var applied = Assert.Single(scene.Manager.ManagerData.Items);
            Assert.Equal(1, scene.Undo.StepCount);

            scene.Undo.Undo();

            Assert.Equal(scene.Items, scene.Manager.ManagerData.Items);
            Assert.Same(scene.Items[0], scene.Manager.ManagerData.Items[0]);
            Assert.Same(scene.Items[1], scene.Manager.ManagerData.Items[1]);

            scene.Undo.Redo();

            Assert.Same(applied, Assert.Single(scene.Manager.ManagerData.Items));
        }

        [Fact]
        public void ApplyFrom_AnEmptyListAndAnEmptyModel_SendsNothingAndRecordsNoUndoStep()
        {
            var scene = ThresholdWith(Array.Empty<Type>(), Array.Empty<Type>());

            scene.Manager.ApplyFrom(scene.Model);

            Assert.Empty(scene.Sent.Sent);
            Assert.Equal(0, scene.Undo.StepCount);
            Assert.Empty(scene.Manager.ManagerData.Items);
        }
    }
}
