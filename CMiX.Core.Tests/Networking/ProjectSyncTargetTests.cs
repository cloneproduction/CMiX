// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Prefabs.Visibility;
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

namespace CMiX.Core.Tests.Networking;

public class ProjectSyncTargetTests
{
    // The target builds the project, and the project activates every pending control. So the target comes first.
    private static (IServiceProvider provider, ISyncTarget target) NewGraph()
    {
        var provider = TestServiceProviderFactory.Create();
        return (provider, provider.GetRequiredService<ISyncTarget>());
    }

    private static MessageValueChanged ValueMessage(Guid id, float value) =>
        new(id, new GenericValueModel<float>(value));

    [Fact]
    public void Apply_OfAValueMessage_ReachesTheValueWithThatIdOnly()
    {
        var (provider, target) = NewGraph();
        var first = provider.GetRequiredService<GenericValue<float>>();
        var second = provider.GetRequiredService<GenericValue<float>>();
        provider.GetRequiredService<ControlRegistry>().ActivateAll();

        target.Apply(ValueMessage(first.ID, 3f));

        Assert.Equal(3f, first.Value);
        Assert.Equal(0f, second.Value);
    }

    [Fact]
    public void Apply_OfAMessageForAnIdSetAfterActivation_ReachesTheControl()
    {
        var (provider, target) = NewGraph();
        var value = provider.GetRequiredService<GenericValue<float>>();
        provider.GetRequiredService<ControlRegistry>().ActivateAll();
        value.ID = Guid.NewGuid();

        target.Apply(ValueMessage(value.ID, 3f));

        Assert.Equal(3f, value.Value);
    }

    [Fact]
    public void Apply_OfAMessageForAnInactiveControl_ChangesNothing()
    {
        var (provider, target) = NewGraph();
        var value = provider.GetRequiredService<GenericValue<float>>();

        target.Apply(ValueMessage(value.ID, 3f));

        Assert.Equal(0f, value.Value);
    }

    [Fact]
    public void Apply_OfAListMessage_ReachesTheManagerByItsManagerDataId()
    {
        var (provider, target) = NewGraph();
        var manager = provider.GetRequiredService<PrefabManager>();
        manager.Activate();
        var id = new Guid("7d1f6c2e-3b4a-4c5d-9e8f-0a1b2c3d4e5f");
        manager.ManagerData.ID = id;
        var source = TestServiceProviderFactory.Create().GetRequiredService<Project>();
        source.CompositionManager.Edits.AddItem(typeof(Composition));
        var model = (CompositionModel)source.CompositionManager.ManagerData.Items[0].ToModel();

        target.Apply(new MessageAddItem(id, model, 0));

        var item = Assert.Single(manager.ManagerData.Items);
        Assert.Equal(model.ID, item.ID);
    }

    [Fact]
    public void Apply_OfATransaction_AppliesThePartsInOrder()
    {
        var (provider, target) = NewGraph();
        var first = provider.GetRequiredService<GenericValue<float>>();
        var second = provider.GetRequiredService<GenericValue<float>>();
        provider.GetRequiredService<ControlRegistry>().ActivateAll();
        var applied = new List<float>();
        first.PropertyChanged += (_, e) => Record(first, e.PropertyName);
        second.PropertyChanged += (_, e) => Record(second, e.PropertyName);

        void Record(GenericValue<float> value, string? property)
        {
            if (property == nameof(value.Value))
                applied.Add(value.Value);
        }

        target.Apply(new MessageTransaction(ManagerIDs.Project,
            [ValueMessage(first.ID, 3f), ValueMessage(second.ID, 4f), ValueMessage(first.ID, 5f)]));

        Assert.Equal(new[] { 3f, 4f, 5f }, applied);
    }

    [Fact]
    public void Apply_OfATransactionWithAPartThatThrows_AppliesTheOthersAndThrows()
    {
        var (provider, target) = NewGraph();
        var first = provider.GetRequiredService<GenericValue<float>>();
        var second = provider.GetRequiredService<GenericValue<float>>();
        var third = provider.GetRequiredService<GenericValue<float>>();
        provider.GetRequiredService<ControlRegistry>().ActivateAll();
        first.PropertyChanged += (_, _) => throw new InvalidOperationException("first");
        second.PropertyChanged += (_, _) => throw new InvalidOperationException("second");

        var error = Assert.Throws<InvalidOperationException>(() => target.Apply(new MessageTransaction(ManagerIDs.Project,
            [ValueMessage(first.ID, 3f), ValueMessage(second.ID, 4f), ValueMessage(third.ID, 5f)])));

        Assert.Equal("first", error.Message);
        Assert.Equal(5f, third.Value);
    }

    // The engine reads the selected item of a list, so a peer with another selection is not in sync.
    [Fact]
    public void AreSame_OfTwoModelsThatDifferOnlyInASelection_IsFalse()
    {
        var (provider, target) = NewGraph();
        var project = provider.GetRequiredService<Project>();
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        var stored = target.Capture();
        Assert.True(target.AreSame(target.Capture(), stored));

        project.CompositionManager.SelectAt(0);

        Assert.False(target.AreSame(target.Capture(), stored));
    }

    [Fact]
    public void Apply_OfAMessageForAnUnknownId_DoesNothing()
    {
        var (provider, target) = NewGraph();
        var value = provider.GetRequiredService<GenericValue<float>>();
        provider.GetRequiredService<ControlRegistry>().ActivateAll();

        target.Apply(ValueMessage(Guid.NewGuid(), 3f));

        Assert.Equal(0f, value.Value);
    }

    [Fact]
    public void Apply_OfAModulatorAssignmentOverTheWire_SetsTheModulatorAndTheOutputOnThePeer()
    {
        var studio = TestServiceProviderFactory.Create();
        var studioScale = (ScaleModifier)studio.GetRequiredService<ControlFactory>().Create(typeof(ScaleModifier));
        studio.GetRequiredService<ControlRegistry>().ActivateAll();
        studioScale.ModulatorManager.Edits.AddItem(typeof(RandomModulator));
        var modulator = (IModulator)studioScale.ModulatorManager.SelectedItem;

        var (engine, target) = NewGraph();
        var engineScale = (ScaleModifier)engine.GetRequiredService<ControlFactory>().Create(studioScale.ToModel());
        engine.GetRequiredService<ControlRegistry>().ActivateAll();

        var sender = new RecordingMessageSender();
        studio.GetRequiredService<ControlMessenger>().Register(sender);
        studioScale.UniformScale.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs[0]));
        var envelope = MessageEnvelope.Of("studio", Assert.Single(sender.Outgoing));
        var read = MessagePackSerialization.Deserialize<MessageEnvelope>(
            new ReadOnlyMemory<byte>(MessagePackSerialization.Serialize(envelope)));

        target.Apply(read.Payload);

        Assert.Equal(modulator.ID, engineScale.UniformScale.ModulatorID);
        Assert.Equal("Value", engineScale.UniformScale.BoundOutputName);
    }

    [Fact]
    public void Apply_OfARemoveOfABoundModulator_RecordsNoStep()
    {
        var (provider, target) = NewGraph();
        var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        provider.GetRequiredService<ControlRegistry>().ActivateAll();
        blur.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        var modulator = (IModulator)blur.ModulatorManager.SelectedItem;
        var value = blur.Modulators.Floats[0];
        value.ModulatorID = modulator.ID;
        var undo = provider.GetRequiredService<UndoManager>();
        undo.Clear();

        target.Apply(new MessageRemoveItem(blur.ModulatorManager.ManagerData.ID, modulator.ID, -1));

        Assert.Empty(blur.ModulatorManager.ManagerData.Items);
        Assert.Null(value.ModulatorID);
        Assert.Equal(0, undo.StepCount);
    }

    [Fact]
    public void Apply_OfAValueMessage_SendsNothingAndRecordsNoStep()
    {
        var (provider, target) = NewGraph();
        var value = provider.GetRequiredService<GenericValue<float>>();
        provider.GetRequiredService<ControlRegistry>().ActivateAll();
        var sender = new RecordingMessageSender();
        provider.GetRequiredService<ControlMessenger>().Register(sender);
        var undo = provider.GetRequiredService<UndoManager>();
        var steps = undo.StepCount;

        target.Apply(ValueMessage(value.ID, 3f));

        Assert.Equal(3f, value.Value);
        Assert.Empty(sender.Sent);
        Assert.Equal(steps, undo.StepCount);
    }

    private static ProjectModel ModelWithASoloedAndAHiddenLayer()
    {
        var project = TestServiceProviderFactory.Create().GetRequiredService<Project>();
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        var layers = ((Composition)project.CompositionManager.SelectedItem).LayerManager;
        for (var i = 0; i < 3; i++)
            layers.Edits.AddItem(typeof(Layer));
        ((Layer)layers.ManagerData.Items[0]).Solo.Value = true;
        ((Layer)layers.ManagerData.Items[1]).Hidden.Value = true;
        return (ProjectModel)project.ToModel();
    }

    [Fact]
    public void ApplySnapshot_AProject_RefreshesTheVisibilityOneTime()
    {
        var (provider, target) = NewGraph();
        var project = provider.GetRequiredService<Project>();
        var visibility = provider.GetRequiredService<VisibilityProcessor>();
        var origins = provider.GetRequiredService<ChangeOrigins>();
        var model = ModelWithASoloedAndAHiddenLayer();
        var raised = 0;
        visibility.Changed += OnVisibilityChanged;

        // A reader sees the whole project, and its changes send no message and record no step.
        void OnVisibilityChanged()
        {
            raised++;
            var layers = ((Composition)Assert.Single(project.CompositionManager.ManagerData.Items)).LayerManager.ManagerData.Items;
            Assert.Equal([false, true, true], layers.Select(layer => visibility.IsHidden(layer.ID)));
            Assert.Equal([layers[0].ID], visibility.VisibleIds.Intersect(layers.Select(layer => layer.ID)));
            Assert.False(project.IsLoading);
            Assert.Equal(ChangeOrigin.Load, origins.Current);
        }

        target.ApplySnapshot(model);
        Assert.Equal(1, raised);

        target.ApplySnapshot(model);
        Assert.Equal(2, raised);
    }

    [Fact]
    public void ApplySnapshot_AModelThatFails_TheNextChangeRefreshesTheVisibility()
    {
        var (provider, target) = NewGraph();
        var project = provider.GetRequiredService<Project>();
        var visibility = provider.GetRequiredService<VisibilityProcessor>();
        var model = ModelWithASoloedAndAHiddenLayer();
        model.PreviewItem = null;
        var raised = 0;
        visibility.Changed += () => raised++;

        for (var call = 0; call < 2; call++)
        {
            Assert.ThrowsAny<Exception>(() => target.ApplySnapshot(model));
            Assert.Equal(1, raised);

            project.Hidden.Value = !project.Hidden.Value;

            Assert.Equal(2, raised);
            raised = 0;
        }
    }
}
