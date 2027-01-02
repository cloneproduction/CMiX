// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Specialized;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Presets;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Undo;
using Microsoft.Extensions.DependencyInjection;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Core.Tests.Undo;

public class TransactionManagerTests
{
    // A running project with a sender that keeps its messages.
    private sealed class Peer
    {
        public Peer()
        {
            var provider = TestServiceProviderFactory.Create(services => services.AddSingleton<TimeProvider>(new FakeTimeProvider()));
            Project = provider.GetRequiredService<Project>();
            Target = provider.GetRequiredService<ISyncTarget>();
            Transactions = provider.GetRequiredService<TransactionManager>();
            Undo = provider.GetRequiredService<UndoManager>();
            Presets = provider.GetRequiredService<FactoryPresets>();
            Applier = provider.GetRequiredService<PresetApplier>();
            FirstValue = provider.GetRequiredService<GenericValue<double>>();
            SecondValue = provider.GetRequiredService<GenericValue<double>>();
            provider.GetRequiredService<ControlRegistry>().ActivateAll();
            provider.GetRequiredService<ControlMessenger>().Register(Sender);
        }

        public Project Project { get; }
        public ISyncTarget Target { get; }
        public TransactionManager Transactions { get; }
        public UndoManager Undo { get; }
        public FactoryPresets Presets { get; }
        public PresetApplier Applier { get; }
        public GenericValue<double> FirstValue { get; }
        public GenericValue<double> SecondValue { get; }
        public RecordingMessageSender Sender { get; } = new();

        public string Hash => ProjectStateHash.Compute(Project);

        // Applies the messages as bytes, as they come from Redis.
        public void Receive(IEnumerable<IMessage> messages)
        {
            foreach (var message in messages)
                Target.Apply(OverTheWire(message));
        }

        private static IMessage OverTheWire(IMessage message)
        {
            var bytes = MessagePackSerialization.Serialize(MessageEnvelope.Of("studio", message)).ToArray();
            return MessagePackSerialization.Deserialize<MessageEnvelope>(new ReadOnlyMemory<byte>(bytes)).Payload;
        }
    }

    private static Composition AddComposition(Peer peer)
    {
        peer.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        return (Composition)peer.Project.CompositionManager.ManagerData.Items[^1];
    }

    private static Layer AddLayer(Composition composition)
    {
        composition.LayerManager.Edits.AddItem(typeof(Layer));
        return (Layer)composition.LayerManager.ManagerData.Items[^1];
    }

    private static ColorMatrix AddColorMatrix(Layer layer)
    {
        layer.TextureModifierManager.Edits.AddItem(typeof(ColorMatrix));
        return (ColorMatrix)layer.TextureModifierManager.ManagerData.Items[^1];
    }

    private static LFOModulator AddBoundLFO(ColorMatrix filter)
    {
        filter.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        var lfo = (LFOModulator)filter.ModulatorManager.ManagerData.Items[^1];
        foreach (var value in filter.Modulators.Floats.Take(3))
            value.SetModulatorCommand.Execute(new ModulatorOutputSelection(lfo, lfo.Outputs[0]));
        return lfo;
    }

    [Fact]
    public void Begin_WithTwoChanges_IsOneStepAndOneMessage()
    {
        var peer = new Peer();

        using (peer.Transactions.Begin())
        {
            peer.FirstValue.Value = 1d;
            peer.SecondValue.Value = 2d;
        }

        Assert.Equal(1, peer.Undo.StepCount);
        Assert.IsType<MessageTransaction>(Assert.Single(peer.Sender.Outgoing));
    }

    [Fact]
    public void Begin_WithAListCommandAndAValueChange_IsOneUndoStep()
    {
        var peer = new Peer();
        var root = peer.Project.CompositionManager;
        var first = AddComposition(peer);
        var second = AddComposition(peer);
        first.SelectedOutput.Value = 1;
        peer.Undo.Clear();

        using (peer.Transactions.Begin())
        {
            root.Edits.MoveItemTo(second, 0);
            first.SelectedOutput.Value = 4;
        }

        Assert.Equal(1, peer.Undo.StepCount);
        peer.Undo.Undo();
        Assert.Equal(new IControl[] { first, second }, root.ManagerData.Items);
        Assert.Equal(1, first.SelectedOutput.Value);
    }

    [Fact]
    public void Begin_WithTwoValueChanges_SendsTheMessagesInTheOrderOfTheChanges()
    {
        var peer = new Peer();

        using (peer.Transactions.Begin())
        {
            peer.SecondValue.Value = 2d;
            peer.FirstValue.Value = 1d;
        }

        var transaction = Assert.IsType<MessageTransaction>(Assert.Single(peer.Sender.Outgoing));
        Assert.Equal([peer.SecondValue.ID, peer.FirstValue.ID],
                     transaction.Messages.Cast<MessageValueChanged>().Select(message => message.ID));
    }

    [Fact]
    public void Begin_InAnotherTransaction_JoinsTheOuterOne()
    {
        var peer = new Peer();

        using (peer.Transactions.Begin())
        {
            using (peer.Transactions.Begin())
                peer.FirstValue.Value = 1d;

            Assert.Equal(0, peer.Undo.StepCount);
            Assert.Empty(peer.Sender.Outgoing);
        }

        Assert.Equal(1, peer.Undo.StepCount);
        Assert.Single(peer.Sender.Outgoing);
    }

    [Fact]
    public void Begin_WithOneValueChangeRightAfterAnother_MergesIntoTheLastStep()
    {
        var peer = new Peer();
        peer.FirstValue.Value = 1d;

        using (peer.Transactions.Begin())
            peer.FirstValue.Value = 2d;

        Assert.Equal(1, peer.Undo.StepCount);
        peer.Transactions.Undo();
        Assert.Equal(0d, peer.FirstValue.Value);
    }

    // Counts how often the step runs and how often it is undone.
    private sealed class CountingUndoCommand : IUndoCommand
    {
        public int Executed { get; private set; }
        public int Undone { get; private set; }

        public void Execute() => Executed++;
        public void Undo() => Undone++;
        public void TakeBackUndo() { }
    }

    [Fact]
    public void Run_ACommand_ExecutesItAndRecordsOneUndoStep()
    {
        var peer = new Peer();
        var command = new CountingUndoCommand();

        peer.Transactions.Run(command);

        Assert.Equal(1, command.Executed);
        Assert.Equal(1, peer.Undo.StepCount);
        peer.Transactions.Undo();
        Assert.Equal(1, command.Undone);
        Assert.False(peer.Undo.CanUndo);
    }

    private static void FailOnChange(object sender, NotifyCollectionChangedEventArgs e) => throw new InvalidOperationException("The list is broken.");

    // Runs the action while a listener of the list throws, then compares the lists, the steps and the engine with before.
    private static void AssertAFailedActionChangesNothing(Peer studio, PrefabManager broken, Action action)
    {
        var engine = new Peer();
        AssertEngineFollows(studio, engine);
        var before = studio.Hash;
        var steps = studio.Undo.StepCount;
        var redoSteps = studio.Undo.RedoStepCount;

        broken.ManagerData.Items.CollectionChanged += FailOnChange;
        var error = Assert.Throws<InvalidOperationException>(action);
        broken.ManagerData.Items.CollectionChanged -= FailOnChange;

        Assert.Equal("The list is broken.", error.Message);
        Assert.Equal(before, studio.Hash);
        Assert.Equal(steps, studio.Undo.StepCount);
        Assert.Equal(redoSteps, studio.Undo.RedoStepCount);
        AssertEngineFollows(studio, engine);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Undo_OfAMoveWithAListThatThrows_KeepsTheStepAndTheLists(bool isNewListBroken)
    {
        var studio = new Peer();
        var from = AddComposition(studio).LayerManager;
        var to = AddComposition(studio).LayerManager;
        var layer = MoveALayer(from, to);

        AssertAFailedActionChangesNothing(studio, isNewListBroken ? to : from, studio.Transactions.Undo);

        Assert.DoesNotContain(layer, from.ManagerData.Items);
        Assert.Same(layer, Assert.Single(to.ManagerData.Items));

        studio.Transactions.Undo();
        Assert.Same(layer, from.ManagerData.Items[0]);
        Assert.Empty(to.ManagerData.Items);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Redo_OfAMoveWithAListThatThrows_KeepsTheStepAndTheLists(bool isNewListBroken)
    {
        var studio = new Peer();
        var from = AddComposition(studio).LayerManager;
        var to = AddComposition(studio).LayerManager;
        var layer = MoveALayer(from, to);
        studio.Transactions.Undo();

        AssertAFailedActionChangesNothing(studio, isNewListBroken ? to : from, studio.Transactions.Redo);

        Assert.Same(layer, from.ManagerData.Items[0]);
        Assert.Empty(to.ManagerData.Items);

        studio.Transactions.Redo();
        Assert.DoesNotContain(layer, from.ManagerData.Items);
        Assert.Same(layer, Assert.Single(to.ManagerData.Items));
    }

    // The undo fails at the new list, then the old list fails while the undo is taken back.
    [Fact]
    public void Undo_OfAMoveWhenEachRemoveThrows_KeepsTheStepAndTheLists()
    {
        var studio = new Peer();
        var from = AddComposition(studio).LayerManager;
        var to = AddComposition(studio).LayerManager;
        var layer = MoveALayer(from, to);
        var before = studio.Hash;
        var steps = studio.Undo.StepCount;
        from.ManagerData.Items.CollectionChanged += FailOnRemove;
        to.ManagerData.Items.CollectionChanged += FailOnRemove;

        Assert.Throws<InvalidOperationException>(studio.Transactions.Undo);

        Assert.Equal(before, studio.Hash);
        Assert.Equal(steps, studio.Undo.StepCount);
        Assert.Same(layer, Assert.Single(to.ManagerData.Items));
    }

    private static void FailOnRemove(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Remove)
            FailOnChange(sender, e);
    }

    // Moves the first of two layers, and gives it.
    private static IControl MoveALayer(PrefabManager from, PrefabManager to)
    {
        from.Edits.AddItem(typeof(Layer));
        from.Edits.AddItem(typeof(Layer));
        var layer = from.ManagerData.Items[0];
        from.SelectAt(0);
        to.Edits.MoveItemToManager(layer, from, 0);
        return layer;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MoveItemToManager_AListThatThrows_KeepsTheItemInTheOldListOnly(bool isNewListBroken)
    {
        var studio = new Peer();
        var from = AddComposition(studio).LayerManager;
        var to = AddComposition(studio).LayerManager;
        from.Edits.AddItem(typeof(Layer));
        from.Edits.AddItem(typeof(Layer));
        var layer = from.ManagerData.Items[0];
        from.SelectAt(0);

        AssertAFailedActionChangesNothing(studio, isNewListBroken ? to : from, () => to.Edits.MoveItemToManager(layer, from, 0));

        Assert.Same(layer, from.ManagerData.Items[0]);
        Assert.Empty(to.ManagerData.Items);
        Assert.Same(from.Collection, Assert.Single(from.ControlRepository.GetCollectionManagers(layer)));

        to.Edits.MoveItemToManager(layer, from, 0);
        studio.Transactions.Undo();
        Assert.Same(layer, from.ManagerData.Items[0]);
        Assert.Empty(to.ManagerData.Items);
    }

    [Fact]
    public void RemoveItem_AListThatThrows_KeepsTheItemAndItsBindings()
    {
        var studio = new Peer();
        var filter = AddColorMatrix(AddLayer(AddComposition(studio)));
        var lfo = AddBoundLFO(filter);

        AssertAFailedActionChangesNothing(studio, filter.ModulatorManager, () => filter.ModulatorManager.Edits.RemoveItem(lfo));

        Assert.Same(lfo, Assert.Single(filter.ModulatorManager.ManagerData.Items));
        Assert.Same(lfo, filter.Modulators.Floats[0].BoundModulator);
    }

    [Fact]
    public void AddItem_AListThatThrows_AddsNothing()
    {
        var studio = new Peer();
        var layers = AddComposition(studio).LayerManager;

        AssertAFailedActionChangesNothing(studio, layers, () => layers.Edits.AddItem(typeof(Layer)));

        Assert.Empty(layers.ManagerData.Items);
        Assert.Empty(layers.ControlRepository.Layers);
    }

    [Fact]
    public void MoveItemTo_AListThatThrows_KeepsTheOrder()
    {
        var studio = new Peer();
        var first = AddComposition(studio);
        AddComposition(studio);
        var root = studio.Project.CompositionManager;

        AssertAFailedActionChangesNothing(studio, root, () => root.Edits.MoveItemTo(first, 1));

        Assert.Same(first, root.ManagerData.Items[0]);
    }

    [Fact]
    public void Begin_ThatThrows_RecordsAndSendsWhatChanged()
    {
        var peer = new Peer();

        void ChangeAndThrow()
        {
            using (peer.Transactions.Begin())
            {
                peer.FirstValue.Value = 1d;
                throw new InvalidOperationException();
            }
        }

        Assert.Throws<InvalidOperationException>(ChangeAndThrow);

        Assert.Equal(1, peer.Undo.StepCount);
        Assert.Single(peer.Sender.Outgoing);

        peer.SecondValue.Value = 2d;
        Assert.Equal(2, peer.Undo.StepCount);
        Assert.Equal(2, peer.Sender.Outgoing.Count);
    }

    [Fact]
    public void Dispose_WhenChangedThrows_SendsWhatChanged()
    {
        var peer = new Peer();
        var transaction = peer.Transactions.Begin();
        peer.FirstValue.Value = 1d;
        peer.Undo.Changed += () => throw new InvalidOperationException();

        Assert.Throws<InvalidOperationException>(transaction.Dispose);

        Assert.Single(peer.Sender.Outgoing);
    }

    [Fact]
    public void Dispose_Twice_KeepsANewTransactionOpen()
    {
        var peer = new Peer();
        var ended = peer.Transactions.Begin();
        ended.Dispose();

        using (peer.Transactions.Begin())
        {
            peer.FirstValue.Value = 1d;
            ended.Revert();
            ended.Dispose();
            Assert.Equal(1d, peer.FirstValue.Value);
            Assert.Equal(0, peer.Undo.StepCount);
        }

        Assert.Equal(1, peer.Undo.StepCount);
    }

    [Fact]
    public void RecordAsOneStep_OfTwoChanges_IsOneMessage()
    {
        var peer = new Peer();

        peer.Transactions.RecordAsOneStep(peer.FirstValue, () =>
        {
            peer.FirstValue.Value = 1d;
            peer.FirstValue.Value = 2d;
        });

        Assert.Equal(1, peer.Undo.StepCount);
        Assert.Single(peer.Sender.Outgoing);
    }

    [Fact]
    public void Revert_OfAnAddAndAPreset_SendsOneMessageThatLeavesTheEngineAsItWas()
    {
        var studio = new Peer();
        var engine = new Peer();
        var layer = AddLayer(AddComposition(studio));
        var filter = AddColorMatrix(layer);
        engine.Receive(studio.Sender.Outgoing);
        var before = engine.Hash;
        var steps = studio.Undo.StepCount;
        studio.Sender.Outgoing.Clear();

        using (var transaction = studio.Transactions.Begin())
        {
            layer.TextureModifierManager.Edits.AddItem(typeof(Blur));
            studio.Applier.ApplyPreset(filter, studio.Presets.For(typeof(ColorMatrixModel))[^1]);
            transaction.Revert();
        }

        Assert.IsType<MessageTransaction>(Assert.Single(studio.Sender.Outgoing));
        Assert.Equal(steps, studio.Undo.StepCount);
        engine.Receive(studio.Sender.Outgoing);
        Assert.Equal(before, engine.Hash);
        Assert.Equal(studio.Hash, engine.Hash);
    }

    [Fact]
    public void AllMessages_OnASecondProject_GiveTheSameStateHash()
    {
        var studio = new Peer();
        var engine = new Peer();
        var compositions = studio.Project.CompositionManager;

        var first = AddComposition(studio);
        var layer = AddLayer(first);
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var filter = AddColorMatrix(layer);
        var lfo = AddBoundLFO(filter);
        AssertEngineFollows(studio, engine);

        filter.Modulators.Floats[4].Value = 0.25f;
        studio.Applier.ApplyPreset(filter, ColorMatrixPresets.All().Single(preset => preset.Name == "Invert Lightness RGB"));
        AssertEngineFollows(studio, engine);

        var copy = (Layer)first.LayerManager.Edits.DuplicateItem(layer);
        var second = AddComposition(studio);
        second.LayerManager.Edits.MoveItemToManager(copy, first.LayerManager, 0);
        AssertEngineFollows(studio, engine);

        filter.ModulatorManager.Edits.RemoveItem(lfo);
        studio.Transactions.Undo();
        Assert.Same(lfo, filter.Modulators.Floats[0].BoundModulator);
        AssertEngineFollows(studio, engine);

        second.LayerManager.Edits.RemoveItem(copy);
        compositions.Edits.RemoveEverywhere(second);
        AssertEngineFollows(studio, engine);

        for (var i = 0; i < 6; i++)
            studio.Transactions.Undo();
        AssertEngineFollows(studio, engine);

        for (var i = 0; i < 4; i++)
            studio.Transactions.Redo();
        AssertEngineFollows(studio, engine);

        compositions.Edits.DuplicateItem(first);
        compositions.ClearSelection();
        AssertEngineFollows(studio, engine);
    }

    private static void AssertEngineFollows(Peer studio, Peer engine)
    {
        engine.Receive(studio.Sender.Outgoing);
        studio.Sender.Outgoing.Clear();

        Assert.Equal(studio.Hash, engine.Hash);
        Assert.Equal(0, engine.Undo.StepCount);
        Assert.Empty(engine.Sender.Outgoing);
    }
}
