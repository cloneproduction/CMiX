using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Drop;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Tree.Drop;

// A move that shared items block is explained to the user by a warning in the log.
public class MoveBlockedTests
{
    private static (ProjectTree Tree, Log Log, Composition A, Composition B) CreateScene()
    {
        var scene = TreeFixtures.CreateScene();
        return (scene.Tree, scene.Provider.GetRequiredService<Log>(), scene.A, scene.B);
    }

    // The first layer of A shares an entity with the second.
    private static void ShareAnEntity(Composition a)
    {
        var first = (Layer)a.LayerManager.ManagerData.Items[0];
        first.ModelEntityManager.Edits.AddItem(typeof(Entity));
        ((Layer)a.LayerManager.ManagerData.Items[1]).ModelEntityManager.Edits.AddExistingItem((IPrefab)first.ModelEntityManager.ManagerData.Items[0]);
    }

    [AvaloniaFact]
    public void Drop_ABlockedMove_AddsAWarningThatTellsTheUserWhy()
    {
        var (tree, log, a, _) = CreateScene();
        ShareAnEntity(a);

        tree.Drops.Drop(tree.CompositionNodes()[0].Children[0], tree.CompositionNodes()[1], DropPosition.Inside);

        var entry = Assert.IsType<LogEntry>(log.Latest);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains(a.Name.Value, entry.Text);
        Assert.Equal(2, a.LayerManager.ManagerData.Items.Count);
    }

    [AvaloniaFact]
    public void Drop_AMoveThatWorks_TellsNothing()
    {
        var (tree, log, a, b) = CreateScene();

        tree.Drops.Drop(tree.CompositionNodes()[0].Children[0], tree.CompositionNodes()[1], DropPosition.Inside);

        Assert.Null(log.Latest);
        Assert.Single(a.LayerManager.ManagerData.Items);
        Assert.Equal(2, b.LayerManager.ManagerData.Items.Count);
    }

    // The entity of B wears the second scene of A. Its worn row would put the scene into the stack of B too.
    [AvaloniaFact]
    public void Drop_AWornSceneRowIntoASecondStack_AddsAWarningThatNamesTheStackThatHoldsIt()
    {
        var (tree, log, a, b) = CreateScene();
        var worn = (Layer)a.LayerManager.ManagerData.Items[1];
        var holder = (Layer)b.LayerManager.ManagerData.Items[0];
        holder.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var textures = ((Entity)holder.ModelEntityManager.ManagerData.Items[0]).Texture.DiffuseTexture.TextureManager;
        textures.Edits.AddExistingItem(worn);
        var row = TreeTestScreen.All(tree.Roots).First(node => ReferenceEquals(node.Item, worn) && !node.IsInStack);

        tree.Drops.Drop(row, tree.CompositionNodes()[1], DropPosition.Inside);
        tree.Drops.Drop(row, tree.CompositionNodes()[1], DropPosition.Inside);

        var entry = Assert.IsType<LogEntry>(log.Latest);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Equal($"Cannot move \"{worn.Name.Value}\" to \"{b.Name.Value}\".\n\"{worn.Name.Value}\" is already in \"{a.Name.Value}\".", entry.Text);
        Assert.Equal(2, entry.Count);
        Assert.Contains(worn, textures.ManagerData.Items);
        Assert.DoesNotContain(worn, b.LayerManager.ManagerData.Items);
    }

    [Fact]
    public void CanDrop_AnyMove_AsksTheRules()
    {
        var (tree, _, _, _) = CreateScene();

        Assert.True(tree.Drag.CanDrop(tree.CompositionNodes()[0], tree.CompositionNodes()[1], DropPosition.After));
        Assert.False(tree.Drag.CanDrop(tree.CompositionNodes()[0], tree.CompositionNodes()[1].Children[0], DropPosition.Inside));
    }
}
