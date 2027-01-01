// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Presets;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Themes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// The main window with an opened fake project: the tree on the left, the inspector on the right. Every entry is closed at the start.
internal sealed class MeasuredScreen : IDisposable
{
    private const double ClickX = 130;

    // Two clicks at one point are a double click, so each click is beside the one before.
    private const double ClickStep = 10;

    private readonly TestWindows windows;
    private int clicks;

    private MeasuredScreen(TestWindows windows, MeasuredProject project, IServiceProvider provider, MainWindow window, Main viewModel)
    {
        this.windows = windows;
        Project = project;
        Provider = provider;
        Window = window;
        ViewModel = viewModel;
        Input = new MeasuredInput(window);
        View = window.GetVisualDescendants().OfType<PanelProjectTree>().Single();
    }

    public MeasuredProject Project { get; }
    public IServiceProvider Provider { get; }
    public MainWindow Window { get; }
    public Main ViewModel { get; }
    public MeasuredInput Input { get; }
    public PanelProjectTree View { get; }
    public PanelInspector Inspector => Window.GetVisualDescendants().OfType<PanelInspector>().Single();
    public ProjectTree Tree => ViewModel.ProjectTree;
    public UndoManager UndoManager => Provider.GetRequiredService<UndoManager>();
    public IReadOnlyList<Composition> Compositions => ViewModel.Project.CompositionManager.ManagerData.Items.Cast<Composition>().ToList();

    // The project comes from a file, as the operator opens it.
    public static MeasuredScreen Show(MeasuredProject project) => Show(project, _ => { });

    public static MeasuredScreen Show(MeasuredProject project, Action<IServiceCollection> replace)
    {
        using var folder = TempFolder.Create("measuredscreen");
        var path = project.Save(folder.Path);

        var windows = new TestWindows();
        // The presets of the user are not a part of the measure. Nothing makes the folder.
        var presets = TempFolder.PathOnly("presets");
        var (provider, window, viewModel) = windows.ShowMainWindow(services =>
        {
            services.AddSingleton(_ => new PresetFiles(presets.Path));
            replace(services);
        });
        provider.GetRequiredService<ProjectSession>().LoadProject(ProjectSerializer.Load(path));
        TestServiceProviderFactory.Pump();
        return new MeasuredScreen(windows, project, provider, window, viewModel);
    }

    public void Dispose()
    {
        windows.Dispose();
        Dispatcher.UIThread.RunJobs();
    }

    public static IReadOnlyList<Layer> LayersOf(Composition composition) => composition.LayerManager.ManagerData.Items.Cast<Layer>().ToList();

    public TreeNode NodeOf(IControl item) => TreeWalk.FindNode(Tree.Roots, node => ReferenceEquals(node.Item, item))!;

    public void OpenEveryEntry() => TestServiceProviderFactory.ExpandAll(Tree);

    // The compositions stay open, so the layers show.
    public void CloseEveryLayer()
    {
        foreach (var node in TreeWalk.AllEntries(Tree.Roots))
            node.IsExpanded = node.Item is Composition;
    }

    // The window at rest with a fresh frame: each entry is at its place. The entries slide again after it.
    public void Settle()
    {
        View.Entries.MoveDuration = TimeSpan.Zero;
        View.Entries.ApplyTreeChanges();
        foreach (var entry in View.Entries.Controls.RealizedEntries)
            TreeEntrySlide.Snap(entry);
        // The first frame takes the drawing of the work before. The second one takes the drawing of now, so nothing waits.
        TreeDragMouse.Render(Window);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        View.Entries.MoveDuration = ThemeMotion.Duration;
    }

    // The entry goes near the top of the view, under the zone of the automatic scroll.
    public void ScrollToTop(TreeNode node)
    {
        View.Entries.ApplyTreeChanges();
        Window.UpdateLayout();
        View.Context.ScrollTo(View.Entries.Bounds.Y + View.Entries.Layout.PlaceOf(TreeKeys.Of(node))!.Y - 2 * View.Entries.Sizes.Pitch);
        Window.UpdateLayout();
    }

    // The entry is near the top of the view and the pointer is on its name, with no hold timer of an earlier press. Gives the point of the click.
    public Point PointAt(TreeNode node)
    {
        ScrollToTop(node);
        Settle();
        clicks++;
        var place = View.Entries.Layout.PlaceOf(TreeKeys.Of(node))!;
        var point = View.Entries.TranslatePoint(new Point(ClickX + clicks % 2 * ClickStep, place.Y + place.EntryHeight / 2), Window)!.Value;
        MoveTo(point);
        return point;
    }

    // The middle of what the window shows of the control. A popup of the headless platform can reach out of the window.
    public Point PointOn(Control control)
    {
        var topLeft = control.TranslatePoint(default, Window)!.Value;
        return new Rect(topLeft, control.Bounds.Size).Intersect(new Rect(Window.Bounds.Size)).Center;
    }

    public void MoveTo(Point point)
    {
        Input.Move(point);
        TestServiceProviderFactory.Pump();
        TestWindows.StopPendingTimers();
    }

    // The command of a key or of a button, and the layout that it causes.
    public void Run(ICommand command)
    {
        Execute(command);
        TestServiceProviderFactory.Pump();
    }

    // The command alone. The layout that it causes waits.
    public static void Execute(ICommand command)
    {
        Assert.True(command.CanExecute(null));
        command.Execute(null);
    }

    // The command of Ctrl+Z.
    public void Undo() => Run(ViewModel.UndoCommand);

    public void Redo() => Run(ViewModel.RedoCommand);

    public void UndoEverything()
    {
        while (UndoManager.CanUndo)
            Undo();
    }

    // The tree shows each entry of the project at its place, and no removed entry.
    public void AssertShowsTheProject()
    {
        var entries = View.Entries;
        Assert.Equal(TreeWalk.VisibleEntries(Tree.Roots), entries.ShownNodes());
        foreach (var control in entries.Controls.RealizedEntries)
        {
            var node = Assert.IsType<TreeNode>(control.DataContext);
            Assert.Same(node, TreeWalk.NearestInTree(node));
            Assert.Equal(entries.Layout.PlaceOf(TreeKeys.Of(node))!.Y, TreeEntryPlaces.GetTop(control));
        }
    }
}
