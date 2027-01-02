// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Tests.Support;
using CMiX.Foundation;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Undo;
using Microsoft.Extensions.DependencyInjection;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Core.Tests.Networking;

// A Studio and an engine in one test. What the Studio changes, the engine shows.
// The messages and the snapshot travel as bytes, as they do between two peers.
public class TwoPeerTests
{
    private sealed class Peer
    {
        public Peer()
        {
            var provider = TestServiceProviderFactory.Create();
            Target = provider.GetRequiredService<ISyncTarget>();
            Project = provider.GetRequiredService<Project>();
            Messenger = provider.GetRequiredService<ControlMessenger>();
            Origins = provider.GetRequiredService<ChangeOrigins>();
            UndoManager = provider.GetRequiredService<UndoManager>();
            StackRules = provider.GetRequiredService<StackRules>();
            provider.GetRequiredService<ControlRegistry>().ActivateAll();
        }

        public ISyncTarget Target { get; }
        public Project Project { get; }
        public ControlMessenger Messenger { get; }
        public ChangeOrigins Origins { get; }
        public UndoManager UndoManager { get; }
        public StackRules StackRules { get; }

        public Layer Layer => (Layer)((Composition)Project.CompositionManager.ManagerData.Items[0]).LayerManager.ManagerData.Items[0];
    }

    // Gives each message to the other peer at once.
    private sealed class Wire : IMessageSender
    {
        private readonly ISyncTarget _receiver;

        public Wire(ISyncTarget receiver) => _receiver = receiver;

        public void SendMessage(IMessage message) =>
            _receiver.Apply(OverTheWire(new MessageEnvelope { Payload = message }).Payload);
    }

    private static T OverTheWire<T>(T sent) =>
        MessagePackSerialization.Deserialize<T>(new ReadOnlyMemory<byte>(MessagePackSerialization.Serialize(sent).ToArray()));

    private static (Peer Studio, Peer Engine) NewPeers()
    {
        var studio = new Peer();
        var engine = new Peer();
        studio.Messenger.Register(new Wire(engine.Target));
        return (studio, engine);
    }

    // The engine joins a Studio that has the project already.
    private static (Peer Studio, Peer Engine) PeersAfterASnapshot()
    {
        var (studio, engine) = NewPeers();
        using (studio.Origins.Enter(ChangeOrigin.Load))
            ProjectWithEveryItem.Fill(studio.Project);
        engine.Target.ApplySnapshot(OverTheWire(studio.Target.Capture()));
        return (studio, engine);
    }

    // The Studio makes the project while the engine runs, so each item travels as a message.
    private static (Peer Studio, Peer Engine) PeersAfterTheMessages()
    {
        var (studio, engine) = NewPeers();
        ProjectWithEveryItem.Fill(studio.Project);
        return (studio, engine);
    }

    private static void ChangeEveryValue(Peer peer)
    {
        var n = 0;
        foreach (var value in ProjectWalker.CollectValues(peer.Project).Values)
            value.Change(n++);
    }

    private static void AssertSameItems(Peer studio, Peer engine) =>
        Assert.Equal(ProjectWalker.Collect(studio.Project).Keys, ProjectWalker.Collect(engine.Project).Keys);

    private static void AssertSameValues(Peer studio, Peer engine)
    {
        AssertSameItems(studio, engine);
        var received = ProjectWalker.CollectValues(engine.Project);

        var different = ProjectWalker.CollectValues(studio.Project)
            .Where(sent => !Equals(sent.Value.Value, received[sent.Key].Value))
            .Select(sent => $"{sent.Key}: {sent.Value.Value} in the Studio, {received[sent.Key].Value} in the engine")
            .ToList();

        Assert.True(received.Count > 3000, $"Only {received.Count} values were found.");
        Assert.True(different.Count == 0,
            $"{different.Count} values do not reach the other peer:{Environment.NewLine}{string.Join(Environment.NewLine, different)}");
    }

    [Fact]
    public void Snapshot_OfEveryItem_GivesTheOtherPeerTheSameProject()
    {
        var (studio, engine) = PeersAfterASnapshot();

        AssertSameValues(studio, engine);
    }

    [Fact]
    public void Change_OfEveryValue_ReachesTheOtherPeer()
    {
        var (studio, engine) = PeersAfterASnapshot();

        ChangeEveryValue(studio);

        AssertSameValues(studio, engine);
    }

    [Fact]
    public void Change_OfThePreviewItem_ReachesTheOtherPeerWithNoUndoStep()
    {
        var (studio, engine) = PeersAfterASnapshot();
        studio.UndoManager.Clear();

        studio.Project.PreviewItem.Value = studio.Layer.ID;
        Assert.Equal(studio.Layer.ID, engine.Project.PreviewItem.Value);

        studio.Project.PreviewItem.Value = Guid.Empty;
        Assert.Equal(Guid.Empty, engine.Project.PreviewItem.Value);
        Assert.False(studio.UndoManager.CanUndo);
    }

    [Fact]
    public void Snapshot_OfThePreviewItem_GivesTheOtherPeerTheSameItem()
    {
        var (studio, engine) = NewPeers();
        using (studio.Origins.Enter(ChangeOrigin.Load))
        {
            ProjectWithEveryItem.Fill(studio.Project);
            studio.Project.PreviewItem.Value = studio.Layer.ID;
        }

        engine.Target.ApplySnapshot(OverTheWire(studio.Target.Capture()));

        Assert.Equal(studio.Layer.ID, engine.Project.PreviewItem.Value);
    }

    [Fact]
    public void UndoAndRedo_OfAValue_ReachTheOtherPeer()
    {
        var (studio, engine) = PeersAfterASnapshot();
        studio.Layer.Name.Value = "Before";
        studio.UndoManager.Clear();
        studio.Layer.Name.Value = "After";

        studio.UndoManager.Undo();
        Assert.Equal("Before", engine.Layer.Name.Value);

        studio.UndoManager.Redo();
        Assert.Equal("After", engine.Layer.Name.Value);
    }

    [Fact]
    public void AddItem_OfEveryType_ReachesTheOtherPeer()
    {
        var (studio, engine) = PeersAfterTheMessages();

        AssertSameValues(studio, engine);
    }

    [Fact]
    public void AddItemAt_Peer_GetsTheSameIndex()
    {
        var (studio, engine) = NewPeers();
        var root = studio.Project.CompositionManager;
        root.Edits.AddItem(typeof(Composition));
        root.Edits.AddItem(typeof(Composition));

        root.Edits.AddItemAt(typeof(Composition), 1, _ => { });

        var received = engine.Project.CompositionManager.ManagerData.Items;
        Assert.Equal(root.SelectedItem.ID, received[1].ID);
        Assert.Equal(root.ManagerData.Items.Select(item => item.ID), received.Select(item => item.ID));
        AssertSameItems(studio, engine);
    }

    [Fact]
    public void Change_OfEveryValueOfAnAddedItem_ReachesTheOtherPeer()
    {
        var (studio, engine) = PeersAfterTheMessages();

        ChangeEveryValue(studio);

        AssertSameValues(studio, engine);
    }

    [Fact]
    public void Change_OfEveryValueAfterADuplicate_ReachesTheOtherPeer()
    {
        var (studio, engine) = PeersAfterASnapshot();
        var layers = ((Composition)studio.Project.CompositionManager.ManagerData.Items[0]).LayerManager;

        var copy = layers.Edits.DuplicateItem(studio.Layer);
        ChangeEveryValue(studio);

        Assert.NotEqual(studio.Layer.ID, copy.ID);
        Assert.Equal(2, layers.ManagerData.Items.OfType<Layer>().Count());
        AssertSameValues(studio, engine);
    }

    [Fact]
    public void GroupItems_OfTwoItems_ReachesTheOtherPeer()
    {
        var (studio, engine) = NewPeers();
        var root = studio.Project.CompositionManager;
        root.Edits.AddItem(typeof(Composition));
        root.Edits.AddItem(typeof(Composition));
        var items = root.ManagerData.Items.ToList();

        var group = (Composition)studio.StackRules.GroupItems(root, items, items[0]);

        var received = (Composition)Assert.Single(engine.Project.CompositionManager.ManagerData.Items);
        Assert.Equal(group.ID, received.ID);
        Assert.Equal(items.Select(item => item.ID), received.LayerManager.ManagerData.Items.Select(item => item.ID));
        AssertSameItems(studio, engine);
    }

    private static Composition RootGroupOf(Peer peer, int index) => (Composition)peer.Project.CompositionManager.ManagerData.Items[index];

    [Fact]
    public void MoveItem_OfARootItemIntoAGroup_ReachesTheOtherPeer()
    {
        var (studio, engine) = NewPeers();
        var root = studio.Project.CompositionManager;
        var group = (Composition)studio.StackRules.AddItem(root, typeof(Composition), 0);
        var moved = (Composition)studio.StackRules.AddItem(root, typeof(Composition), 1);
        moved.SelectedOutput.Value = 3;
        Assert.Equal(3, RootGroupOf(engine, 1).SelectedOutput.Value);

        var result = studio.StackRules.MoveItem(moved, root, group.LayerManager, 0);

        Assert.True(result.Moved);
        Assert.Equal(0, moved.SelectedOutput.Value);
        var receivedGroup = (Composition)Assert.Single(engine.Project.CompositionManager.ManagerData.Items);
        Assert.Equal(group.ID, receivedGroup.ID);
        var received = (Composition)Assert.Single(receivedGroup.LayerManager.ManagerData.Items);
        Assert.Equal(moved.ID, received.ID);
        Assert.Equal(0, received.SelectedOutput.Value);
        AssertSameItems(studio, engine);
    }

    [Fact]
    public void MoveItemInNewScene_OfAnEntityToTheRoot_ReachesTheOtherPeer()
    {
        var (studio, engine) = NewPeers();
        var root = studio.Project.CompositionManager;
        var group = (Composition)studio.StackRules.AddItem(root, typeof(Composition), 0);
        group.SelectedOutput.Value = 3;
        group.LayerManager.Edits.AddItem(typeof(Layer));
        var from = (Layer)group.LayerManager.ManagerData.Items[0];
        from.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = from.ModelEntityManager.ManagerData.Items[0];

        var scene = (Layer)studio.StackRules.MoveItemInNewScene(entity, from.ModelEntityManager, root, 0);

        Assert.Equal(3, scene.SelectedOutput.Value);
        var rootItems = engine.Project.CompositionManager.ManagerData.Items;
        Assert.Equal(new[] { scene.ID, group.ID }, rootItems.Select(item => item.ID));
        var received = (Layer)rootItems[0];
        Assert.Equal(entity.ID, Assert.Single(received.ModelEntityManager.ManagerData.Items).ID);
        Assert.Equal(scene.Name.Value, received.Name.Value);
        Assert.Equal(3, received.SelectedOutput.Value);
        var receivedFrom = (Layer)Assert.Single(((Composition)rootItems[1]).LayerManager.ManagerData.Items);
        Assert.Empty(receivedFrom.ModelEntityManager.ManagerData.Items);
        AssertSameItems(studio, engine);
    }

    [Fact]
    public void Click_OnEveryButton_ReachesTheOtherPeer()
    {
        var (studio, engine) = PeersAfterASnapshot();
        var clicked = new List<string>();
        foreach (var (path, button) in ProjectWalker.CollectButtons(engine.Project))
            button.Click += (_, _) => clicked.Add(path);

        var buttons = ProjectWalker.CollectButtons(studio.Project);
        foreach (var button in buttons.Values)
            button.OnClick();

        Assert.NotEmpty(buttons);
        Assert.Equal(buttons.Keys, clicked);
    }
}
