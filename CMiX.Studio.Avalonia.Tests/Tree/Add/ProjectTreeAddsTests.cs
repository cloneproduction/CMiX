using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.Studio.Avalonia.Views.Tree;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using Entity = CMiX.Core.Entities.Entity;
using Layer = CMiX.Core.Compositing.Layer;
using Project = CMiX.Core.Compositing.Project;

namespace CMiX.Studio.Avalonia.Tests.Tree.Add;

// ProjectTree.GetAddGroups feeds the Add panel of the menu of an entry, of the menu of the space and of the toolbar.
public class ProjectTreeAddsTests : IDisposable
{
    private readonly List<Window> windows = [];

    public void Dispose()
    {
        foreach (var window in windows)
        {
            if (window.GetVisualDescendants().OfType<PanelProjectTree>().FirstOrDefault() is { } view)
                view.MenuAddPanel.Close();

            foreach (var control in window.GetVisualDescendants().OfType<Control>())
                control.ContextMenu?.Close();

            window.Close();
        }
    }

    private sealed class Scene
    {
        public Window Window { get; init; } = null!;
        public PanelProjectTree View { get; init; } = null!;
        public ProjectTree Tree { get; init; } = null!;
        public Project Project { get; init; } = null!;
        public Composition A { get; init; } = null!;

        public Button AddButton => View.GetVisualDescendants().OfType<Button>().First(button => button.Name == "addButton");
        public PanelAdd Panel => View.MenuAddPanel;
        public TreeNode LayerNode => Tree.CompositionNodes()[0].Children[0];

        public EntryTree EntryOf(TreeNode node) => View.Entries.EntryOf(node)!;

        public void Click(Control control) => Window.Click(control);
    }

    // One composition with one layer, and one entity in the layer.
    private Scene Show()
    {
        var provider = TestServiceProviderFactory.Create();
        var project = provider.GetRequiredService<Project>();
        project.CompositionManager.AddItem(typeof(Composition));
        var a = (Composition)project.CompositionManager.ManagerData.Items[0];
        a.LayerManager.AddItem(typeof(Layer));
        ((Layer)a.LayerManager.ManagerData.Items[0]).ModelEntityManager.AddItem(typeof(Entity));

        var tree = TreeFixtures.CreateTree(provider);
        var (window, view) = TreeTestScreen.Show(tree, 400, 900);
        windows.Add(window);
        view.GetVisualDescendants().OfType<ToolbarProjectTree>().Single().IsVisible = true;
        window.Settle();
        return new Scene { Window = window, View = view, Tree = tree, Project = project, A = a };
    }

    private static List<string> Flat(IEnumerable<MenuItem> entries) =>
        entries.SelectMany(entry => Equals(entry.Header, "Add") ? entry.Items.OfType<MenuItem>() : [entry])
            .Select(entry => entry.Header?.ToString() ?? string.Empty)
            .ToList();

    [AvaloniaFact]
    public void GetAddGroups_ALayerEntry_ListsTheSameEntriesInTheModelAndTheToolbar()
    {
        var screen = Show();
        var node = screen.LayerNode;
        var model = screen.Tree.GetAddGroups(node).SelectMany(group => group.Header == "Content" ? group.Items : group.Leaves).Where(add => add.Enabled).Select(add => add.Id).ToHashSet();

        screen.Tree.SelectedNode = node;
        screen.Click(screen.AddButton);

        Assert.NotEmpty(model);
        Assert.Equal(model, screen.Panel.List.Groups!.SelectMany(group => group.Items).Select(item => ((TreeAdd)item.Value!).Id).ToHashSet());
    }

    [AvaloniaFact]
    public void GetAddGroups_NoNode_EnablesTheGroupAndTheScene()
    {
        var screen = Show();

        screen.View.Scroller.RaiseEvent(new ContextRequestedEventArgs { Source = screen.View.Scroller });
        Dispatcher.UIThread.RunJobs();

        Assert.DoesNotContain(screen.View.Menu!.Items.OfType<MenuItem>(), item => Equals(item.Header, "Add"));
        var entries = screen.Tree.GetAddGroups(null).Single(group => group.Header == "Composable").Items.Where(item => item.Enabled).Select(item => item.Header);
        Assert.Equal(["Group", "Scene"], entries);
    }

    [AvaloniaFact]
    public void AddButton_NothingSelected_OpensThePanelAndAddsNothingAtOnce()
    {
        var screen = Show();
        screen.Tree.SelectedNode = null;

        screen.Click(screen.AddButton);

        Assert.Equal(1, screen.Project.CompositionManager.ManagerData.Items.Count);
        Assert.True(screen.Panel.IsOpen);
    }
}
