using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Rendering;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Views.Rendering;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Collection;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Rendering;

// The list of the outputs. The count of outputs is fixed, so the list shows all of them and has no resize handle.
public class PanelOutputMappingsTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static PanelOutputMappings Panel() => new()
    {
        DataContext = TestServiceProviderFactory.Create().GetRequiredService<Project>().OutputMappingManager
    };

    private void Show(Control content, double windowHeight = 1200)
    {
        windows.Add(new Window { Content = content, Width = 500, Height = windowHeight }).Show();
        Dispatcher.UIThread.RunJobs();
    }

    private static ListBox OutputList(Control panel) => panel.GetVisualDescendants().OfType<ListBox>().Single();

    [AvaloniaFact]
    public void TheList_ShowsAllTheOutputs_WithoutScrolling()
    {
        var panel = Panel();
        Show(panel);
        var scroll = OutputList(panel).GetVisualDescendants().OfType<ScrollViewer>().First();

        Assert.Equal(OutputMappingManager.SlotCount, OutputList(panel).ItemCount);
        Assert.Equal(scroll.Extent.Height, scroll.Viewport.Height);
    }

    [AvaloniaFact]
    public void Show_TheEntriesOfTheList_HaveNoVisibilityToggle()
    {
        var panel = Panel();
        Show(panel);

        Assert.Empty(OutputList(panel).GetVisualDescendants().OfType<ToggleButton>());
    }

    // The Output setting of a new root composition of the project.
    private static (Project Project, Composition Composition, OutputState Output) RootOutput()
    {
        var provider = TestServiceProviderFactory.Create();
        var project = provider.GetRequiredService<Project>();
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)project.CompositionManager.SelectedItem;
        var output = new OutputState(composition, project.CompositionManager, provider.GetRequiredService<OutputRules>(), project.OutputMappingManager);
        return (project, composition, output);
    }

    [AvaloniaFact]
    public void Show_TheOutputMappingOfAComposition_OffersEveryOutput()
    {
        var view = new CMiX.Studio.Avalonia.Views.Compositing.SettingsOutput { DataContext = RootOutput().Output };
        Show(view);

        var list = view.GetVisualDescendants().OfType<ListBox>().Single();
        var numbers = list.GetVisualDescendants().OfType<ListBoxItem>()
            .Select(item => item.GetVisualDescendants().OfType<TextBlock>().Single().Text);

        Assert.Equal(Enumerable.Range(1, OutputMappingManager.SlotCount).Select(n => n.ToString()), numbers);
    }

    [AvaloniaFact]
    public void Show_TheOutputMappingOfAComposition_GivesEachNumberTheNameOfItsSlotAsTooltip()
    {
        var (project, _, output) = RootOutput();
        project.OutputMappingManager.Items[1].Name.Value = "Dome";
        var view = new CMiX.Studio.Avalonia.Views.Compositing.SettingsOutput { DataContext = output };
        Show(view);

        var tips = view.GetVisualDescendants().OfType<ListBoxItem>().Select(ToolTip.GetTip).ToArray();

        Assert.Equal(OutputMappingManager.SlotCount, tips.Length);
        Assert.Equal("Output 1", tips[0]);
        Assert.Equal("Dome", tips[1]);
    }

    [AvaloniaFact]
    public void Click_TheSecondButtonOfTheOutputMapping_SelectsTheSecondOutputMapping()
    {
        var (project, composition, output) = RootOutput();
        var view = new CMiX.Studio.Avalonia.Views.Compositing.SettingsOutput { DataContext = output };
        Show(view);

        var items = view.GetVisualDescendants().OfType<ListBoxItem>().ToList();
        var window = TopLevel.GetTopLevel(view)!;
        var point = items[1].TranslatePoint(new Point(items[1].Bounds.Width / 2, items[1].Bounds.Height / 2), window)!.Value;
        window.MouseMove(point);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.Same(project.OutputMappingManager.Items[1], composition.SelectedOutputMapping);
    }

    [AvaloniaFact]
    public void Show_TheList_HasNoResizeHandle()
    {
        var panel = Panel();
        Show(panel);

        Assert.Empty(OutputList(panel).GetVisualDescendants().OfType<Border>().Where(border => border.Name == "resizeBorder"));
        Assert.IsNotType<ListBoxCMiX>(OutputList(panel));
    }

    [AvaloniaFact]
    public void Wheel_OverTheList_ScrollsThePanelAround()
    {
        var panel = Panel();
        var outer = new ScrollViewer { Content = panel };
        Show(outer, windowHeight: 220);
        Assert.True(outer.Extent.Height > outer.Viewport.Height);
        var presenter = OutputList(panel).GetVisualDescendants().OfType<ScrollContentPresenter>().First();

        presenter.RaiseEvent(new PointerWheelEventArgs(
            presenter, new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true), TopLevel.GetTopLevel(presenter)!,
            new Point(20, 20), 0, new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other),
            KeyModifiers.None, new Vector(0, -1))
        { RoutedEvent = InputElement.PointerWheelChangedEvent });
        Dispatcher.UIThread.RunJobs();

        Assert.True(outer.Offset.Y > 0);
    }
}
