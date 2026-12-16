using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.Notices;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Drop;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Tree.Drop
{
    // A move that shared items block is explained to the user by a warning in the notice log.
    public class MoveBlockedTests
    {
        private static (ProjectTree Tree, NoticeLog Notices, Composition A, Composition B) CreateScene()
        {
            var scene = TreeFixtures.CreateScene();
            return (scene.Tree, scene.Provider.GetRequiredService<NoticeLog>(), scene.A, scene.B);
        }

        // The first layer of A shares an entity with the second.
        private static void ShareAnEntity(Composition a)
        {
            var first = (Layer)a.LayerManager.ManagerData.Items[0];
            first.ModelEntityManager.AddItem(typeof(Entity));
            ((Layer)a.LayerManager.ManagerData.Items[1]).ModelEntityManager.AddExistingItem((IPrefab)first.ModelEntityManager.ManagerData.Items[0]);
        }

        [AvaloniaFact]
        public void Drop_ABlockedMove_AddsAWarningThatTellsTheUserWhy()
        {
            var (tree, notices, a, _) = CreateScene();
            ShareAnEntity(a);

            tree.Drop(tree.CompositionNodes()[0].Children[0].Children[0], tree.CompositionNodes()[1], DropPosition.Inside);

            var notice = Assert.IsType<Notice>(notices.Latest);
            Assert.Equal(NoticeLevel.Warning, notice.Level);
            Assert.Contains(a.Name.Value, notice.Text);
            Assert.Equal(2, a.LayerManager.ManagerData.Items.Count);
        }

        [AvaloniaFact]
        public void Drop_AMoveThatWorks_TellsNothing()
        {
            var (tree, notices, a, b) = CreateScene();

            tree.Drop(tree.CompositionNodes()[0].Children[0].Children[0], tree.CompositionNodes()[1], DropPosition.Inside);

            Assert.Null(notices.Latest);
            Assert.Single(a.LayerManager.ManagerData.Items);
            Assert.Equal(2, b.LayerManager.ManagerData.Items.Count);
        }

        [Fact]
        public void CanDrop_AnyMove_AsksTheRules()
        {
            var (tree, _, _, _) = CreateScene();

            Assert.True(tree.CanDrop(tree.CompositionNodes()[0], tree.CompositionNodes()[1], DropPosition.After));
            Assert.False(tree.CanDrop(tree.CompositionNodes()[0], tree.CompositionNodes()[1], DropPosition.Inside));
        }
    }
}
