using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using Entity = CMiX.Core.Compositing.Entity;
using Layer = CMiX.Core.Compositing.Layer;
using Project = CMiX.Core.Compositing.Project;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests.Tree.Add
{
    // ProjectTree.GetAddGroups feeds the Add panel of the menu of an entry, of the menu of the space and of the toolbar. GetAddChoices feeds the toolbar enablement.
    public class ProjectTreeAddsTests : IDisposable
    {
        private readonly List<Window> windows = new();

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
            public TreeNode LayerNode => Tree.CompositionNodes()[0].Children[0].Children[0];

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
            return new Scene { Window = window, View = view, Tree = tree, Project = project, A = a };
        }

        private static List<string> Flat(IEnumerable<MenuItem> entries) =>
            entries.SelectMany(entry => Equals(entry.Header, "Add") ? entry.Items.OfType<MenuItem>() : new[] { entry })
                .Select(entry => entry.Header?.ToString() ?? string.Empty)
                .ToList();

        [AvaloniaFact]
        public void GetAddGroups_ALayerEntry_ListsTheSameGroupsInTheEntryMenuAndTheToolbar()
        {
            var screen = Show();
            var node = screen.LayerNode;
            var model = screen.Tree.GetAddChoices(node).Select(add => add.Header).ToList();

            // The Add entry of the menu of the entry opens a panel with the groups of the entry.
            var entry = screen.EntryOf(node);
            entry.RaiseEvent(new ContextRequestedEventArgs { Source = entry });
            Dispatcher.UIThread.RunJobs();
            var menu = screen.View.Menu!;
            menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "Add")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            var entryGroups = screen.View.MenuAddPanel.List.Groups!.Where(group => group.HasEnabledItems).Select(PanelAddEntries.NameOf).ToList();
            menu.Close();

            // The panel of the toolbar: the same groups, then the project.
            screen.Tree.SelectedNode = node;
            screen.Click(screen.AddButton);
            var groups = screen.Panel.List.Groups!.Where(group => group.HasEnabledItems).ToList();

            Assert.NotEmpty(model);
            Assert.Equal(new[] { "Content", "Filter", "Modifier", "Composition" }, entryGroups);
            Assert.Equal(entryGroups, groups.Select(PanelAddEntries.NameOf));
            Assert.Equal(model.Take(5), groups.Single(group => group.Header == "Content").Items.Where(item => item.IsEnabled).Select(item => item.Text));
        }

        [AvaloniaFact]
        public void GetAddChoices_NoNode_OffersAddComposition()
        {
            var screen = Show();

            Assert.Equal(new[] { "Add Composition" }, screen.Tree.GetAddChoices(null).Select(add => add.Header));

            screen.View.Scroller.RaiseEvent(new ContextRequestedEventArgs { Source = screen.View.Scroller });
            Dispatcher.UIThread.RunJobs();

            // The menu of the space has the Add entry, which opens the panel of the project. Nothing is added by the menu itself.
            Assert.Equal(new[] { "Add" }, screen.View.Menu!.Items.OfType<MenuItem>().Take(1).Select(item => item.Header?.ToString()));
            var entries = screen.Tree.GetAddGroups(null).SelectMany(group => group.Items).Where(item => item.Enabled).Select(item => item.Header);
            Assert.Equal(new[] { "Composition" }, entries);
        }

        [AvaloniaFact]
        public void GetAddChoices_AnEntityEntry_OffersAddCompositionOnlyLast()
        {
            var screen = Show();
            var entity = screen.Tree.CompositionNodes()[0].Children[0].Children[0].Children.Single(group => group.Group is EntitiesGroup).Children[0];

            var adds = screen.Tree.GetAddChoices(entity);

            Assert.NotEmpty(adds.SkipLast(1));
            Assert.DoesNotContain(adds.SkipLast(1), add => add.Header == "Add Composition");
            Assert.Equal("Add Composition", adds[^1].Header);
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
}
