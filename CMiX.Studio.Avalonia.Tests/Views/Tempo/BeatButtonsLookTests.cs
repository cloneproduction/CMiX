using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Tempo;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Positioning;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Tempo;

// The buttons of a beat row take their corners from their place in the row.
public class BeatButtonsLookTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private ControlPosition PositionOfButton(Control view, string content)
    {
        windows.Add(new Window { Content = view, Width = 400, Height = 100 }).Show();
        Dispatcher.UIThread.RunJobs();
        // The buttons + and - are icon buttons: + has the icon Add, - has the icon Sub. The pause toggle has the icon Pause. The other buttons have a text.
        // The step buttons of a DragValue have a name. The buttons of the view have none.
        var button = content is "+" or "-"
            ? view.GetVisualDescendants().OfType<CMiX.UI.Controls.Buttons.ButtonIcon>().First(candidate => candidate.Name is null && candidate.IconKey == (content == "+" ? "Add" : "Sub"))
            : view.GetVisualDescendants().OfType<ContentControl>().First(candidate => candidate.Content as string == content || (candidate.Content as AppIcon)?.IconKey == content);
        return PositionedControl.GetPosition(button);
    }

    [AvaloniaTheory]
    [InlineData("-", ControlPosition.None)]
    [InlineData("+", ControlPosition.Right)]
    public void PanelBeat_Buttons_TakeTheirCorners(string content, ControlPosition expected) =>
        Assert.Equal(expected, PositionOfButton(new PanelBeat(), content));

    [AvaloniaTheory]
    [InlineData("Pause", ControlPosition.Left)]
    [InlineData("-", ControlPosition.None)]
    [InlineData("+", ControlPosition.Right)]
    public void PanelTempo_Buttons_TakeTheirCorners(string content, ControlPosition expected) =>
        Assert.Equal(expected, PositionOfButton(new PanelTempo(), content));

    [AvaloniaFact]
    public void Show_PanelBeat_TheSpeedButtonsHaveTheTooltipsOfPanelTempo()
    {
        var tips = new List<object?[]>();

        foreach (var view in new Control[] { new PanelBeat(), new PanelTempo() })
        {
            windows.Add(new Window { Content = view, Width = 400, Height = 100 }).Show();
            Dispatcher.UIThread.RunJobs();
            var buttons = view.GetVisualDescendants().OfType<CMiX.UI.Controls.Buttons.ButtonIcon>().Where(button => button.Name is null).ToList();

            // A button that changes its enabled state writes its tooltip again.
            foreach (var button in buttons)
            {
                button.IsEnabled = false;
                button.IsEnabled = true;
            }

            tips.Add(new[] { "Add", "Sub" }.Select(key => ToolTip.GetTip(buttons.Single(button => button.IconKey == key))).ToArray());
        }

        Assert.All(tips[1], Assert.NotNull);
        Assert.Equal(tips[1], tips[0]);
    }

    // The BPM value is the first field of the stitched row: it draws the full input outline, so Sub has its left line.
    [AvaloniaFact]
    public void Show_PanelBeat_TheBpmValueHasTheInputOutline()
    {
        var view = new PanelBeat();
        windows.Add(new Window { Content = view, Width = 400, Height = 100 }).Show();
        Dispatcher.UIThread.RunJobs();

        var value = view.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "mainBorder");
        var line = (global::Avalonia.Thickness)global::Avalonia.Application.Current!.FindResource("OutlineThickness")!;

        Assert.Equal(ControlPosition.Left, PositionedControl.GetPosition(value));
        Assert.Equal(line, value.BorderThickness);
        Assert.Same(global::Avalonia.Application.Current.FindResource("OutlineInputBrush"), value.BorderBrush);
    }

    [AvaloniaFact]
    public void Show_PanelBeat_TheBpmValueIsAnInputAndTheBeatFlashIsOn()
    {
        var view = new PanelBeat();
        windows.Add(new Window { Content = view, Width = 400, Height = 100 }).Show();
        Dispatcher.UIThread.RunJobs();

        var value = view.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "mainBorder");
        var flash = value.GetVisualDescendants().OfType<CMiX.UI.Positioning.BorderPositioned>().Single();

        Assert.Same(global::Avalonia.Application.Current!.FindResource("SurfaceInputBrush"), value.Background);
        Assert.Same(global::Avalonia.Application.Current.FindResource("SurfaceOnBrush"), flash.Background);
    }

    [AvaloniaFact]
    public void Show_TheBeatPanels_RaiseTheirIconButtons()
    {
        foreach (var view in new Control[] { new PanelBeat(), new PanelTempo() })
        {
            windows.Add(new Window { Content = view, Width = 400, Height = 100 }).Show();
            Dispatcher.UIThread.RunJobs();
            var buttons = view.GetVisualDescendants().OfType<CMiX.UI.Controls.Buttons.ButtonIcon>().Where(button => button.Name is null).ToList();

            Assert.NotEmpty(buttons);
            Assert.All(buttons, button => Assert.Equal(ButtonSurface.Raised, ButtonLook.GetSurface(button)));
        }
    }
}
