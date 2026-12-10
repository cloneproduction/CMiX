using CMiX.Core;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Sources;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.Editing;
using CMiX.Studio.Avalonia.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests
{
    // A move from the buttons or the drag handle is one change of the list, one message for the peers and one undo step.
    public class ReorderThroughManagerTests
    {
        private sealed class Scene
        {
            public PrefabManager Manager { get; init; } = null!;
            public ManagerReorder Reorder { get; init; } = null!;
            public UndoManager Undo { get; init; } = null!;
            public List<MessageMoveItem> Moves { get; init; } = null!;
            public List<IControl> Items { get; init; } = null!;

            public List<int> Order => Manager.ManagerData.Items.Select(item => Items.IndexOf(item)).ToList();
        }

        private sealed class MoveRecorder : IMessageSender
        {
            public List<MessageMoveItem> Moves { get; } = new();

            public void SendMessage(IMessage message)
            {
                if (message is MessageMoveItem move) Moves.Add(move);
            }
        }

        private static Scene FourItems()
        {
            var provider = TestServiceProviderFactory.Create();
            var manager = provider.GetRequiredService<PrefabManager>();
            for (var i = 0; i < 4; i++)
                manager.AddItem(typeof(TouchBlob));

            var recorder = new MoveRecorder();
            provider.GetRequiredService<ControlMessenger>().Register(recorder);
            var undo = provider.GetRequiredService<UndoManager>();
            undo.Clear();
            return new Scene
            {
                Manager = manager,
                Reorder = new ManagerReorder(manager.ManagerData, manager.MoveItem),
                Undo = undo,
                Moves = recorder.Moves,
                Items = manager.ManagerData.Items.ToList()
            };
        }

        [Fact]
        public void MoveItemDown_FromTheButton_MovesTheItemSendsOneMessageAndIsOneUndoStep()
        {
            var setup = FourItems();

            setup.Manager.MoveItemDownCommand.Execute(setup.Items[0]);

            Assert.Equal(new List<int> { 1, 0, 2, 3 }, setup.Order);
            var move = Assert.Single(setup.Moves);
            Assert.Equal((setup.Manager.ManagerData.ID, 0, 1), (move.ID, move.OldIndex, move.NewIndex));

            setup.Undo.Undo();

            Assert.Equal(new List<int> { 0, 1, 2, 3 }, setup.Order);

            setup.Undo.Undo();

            Assert.Equal(new List<int> { 0, 1, 2, 3 }, setup.Order);
        }

        [Fact]
        public void MoveItemUp_FromTheButton_MovesTheItemSendsOneMessageAndIsOneUndoStep()
        {
            var setup = FourItems();

            setup.Manager.MoveItemUpCommand.Execute(setup.Items[3]);

            Assert.Equal(new List<int> { 0, 1, 3, 2 }, setup.Order);
            var move = Assert.Single(setup.Moves);
            Assert.Equal((3, 2), (move.OldIndex, move.NewIndex));

            setup.Undo.Undo();

            Assert.Equal(new List<int> { 0, 1, 2, 3 }, setup.Order);
        }

        [Fact]
        public void MoveItemUpAndDown_AtTheEdgesAndForNoItem_MoveNothing()
        {
            var setup = FourItems();

            setup.Manager.MoveItemUpCommand.Execute(setup.Items[0]);
            setup.Manager.MoveItemDownCommand.Execute(setup.Items[3]);
            setup.Manager.MoveItemUpCommand.Execute(null);
            setup.Manager.MoveItemDownCommand.Execute(null);

            Assert.Equal(new List<int> { 0, 1, 2, 3 }, setup.Order);
            Assert.Empty(setup.Moves);
            Assert.Equal(0, setup.Undo.StepCount);
        }

        [Fact]
        public void Drop_AnItem_MovesItSendsOneMessageAndIsOneUndoStep()
        {
            var setup = FourItems();

            setup.Reorder.Dropped(0, 3);

            Assert.Equal(new List<int> { 1, 2, 0, 3 }, setup.Order);
            var move = Assert.Single(setup.Moves);
            Assert.Equal((0, 2), (move.OldIndex, move.NewIndex));

            setup.Undo.Undo();

            Assert.Equal(new List<int> { 0, 1, 2, 3 }, setup.Order);
        }

        [Fact]
        public void Redo_AMove_MovesTheItemAgain()
        {
            var setup = FourItems();
            setup.Manager.MoveItemDownCommand.Execute(setup.Items[0]);
            setup.Undo.Undo();

            setup.Undo.Redo();

            Assert.Equal(new List<int> { 1, 0, 2, 3 }, setup.Order);
        }

        [Fact]
        public void Move_TheSelectedItem_KeepsItSelected()
        {
            var setup = FourItems();
            setup.Manager.SelectAt(0);
            setup.Undo.Clear();

            setup.Manager.MoveItemDownCommand.Execute(setup.Items[0]);

            Assert.Same(setup.Items[0], setup.Manager.SelectedItem);
            Assert.Equal(1, setup.Manager.ManagerData.SelectedIndex);
        }
    }
}
