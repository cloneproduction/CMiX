// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Shell.Logs;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Controls.Curves;
using CMiX.UI.KeyHints;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Windows;

// The footer of the main window: the key hints of the control under the pointer at the left, then the latest entry, centered in the rest.
// The setting InterfaceState.ShowKeyHints hides the hints. The strip takes no click and no focus.
public class MainWindowFooterTests : IDisposable
{
    private readonly TestWindows windows = new();
    private TreeMainScreen? screen;

    public void Dispose()
    {
        screen?.View.MenuAddPanel.Close();
        windows.Dispose();
        Dispatcher.UIThread.RunJobs();
    }

    private TreeMainScreen Show()
    {
        screen = TreeMainScreen.Show(windows, panel: PanelChoice.Tree);
        screen.Window.Settle();
        return screen;
    }

    private static KeyHintStrip StripOf(TreeMainScreen shown) => shown.Window.FindControl<KeyHintStrip>("hintStrip")!;

    private static PanelLog LogEntryOf(TreeMainScreen shown) => shown.Window.GetVisualDescendants().OfType<PanelLog>().Single();

    private static Border FooterOf(TreeMainScreen shown) => (Border)StripOf(shown).GetVisualParent()!.GetVisualParent()!;

    private static string[] Words(TreeMainScreen shown) => StripOf(shown).Content!.Hints.Select(hint => hint.Words).ToArray();

    private static string?[] Texts(KeyHintStrip strip) => strip.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).ToArray();

    private static double Left(Visual visual, Window window) => visual.TranslatePoint(default, window)!.Value.X;

    private static double Right(Visual visual, Window window) => visual.TranslatePoint(new Point(visual.Bounds.Width, 0), window)!.Value.X;

    private static void HoverTree(TreeMainScreen shown) => shown.Window.Hover(shown.View.Scroller);

    private static TextBoxSearchTree SearchFieldOf(TreeMainScreen shown) => shown.Window.GetVisualDescendants().OfType<TextBoxSearchTree>().Single();

    private static readonly string[] SearchWords = ["next", "previous", "to tree", "clear"];

    private const string LongEntry =
        "The project file of the show cannot open, because the folder of the media files is not in its place on this disk. " +
        "Open the Preferences, set the folder of the media files, then open the project file again.";

    [AvaloniaFact]
    public void Move_OverTheTree_ShowsTheIdleHintsInTheFooter()
    {
        var shown = Show();

        HoverTree(shown);

        Assert.Equal(new[] { "move", "select", "open", "menu", "add", "inspect", "undo" }, Words(shown));
        Assert.Contains("SHIFT+A", Texts(StripOf(shown)));
        Assert.True(StripOf(shown).IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Move_OffTheTree_EmptiesTheFooter()
    {
        var shown = Show();
        HoverTree(shown);

        shown.Window.Hover(shown.Window.FindControl<Border>("titleBar")!);

        Assert.Null(StripOf(shown).Content);
        Assert.Empty(Texts(StripOf(shown)));
    }

    [AvaloniaFact]
    public void Move_OverAnEntry_ShowsItsNameWithTheTreeHints()
    {
        var shown = Show();
        var node = shown.LayerNode(0);
        var entry = shown.View.Entries.EntryOf(node)!;

        shown.Window.Hover(entry);

        Assert.False(string.IsNullOrEmpty(node.Header));
        Assert.Equal(node.Header, StripOf(shown).Content!.Title);
        Assert.Equal(new[] { "move", "select", "open", "menu", "add", "inspect", "undo" }, Words(shown));
        Assert.Equal(node.Header.ToUpperInvariant(), Texts(StripOf(shown))[0]);
    }

    [AvaloniaFact]
    public void Focus_TheSearchFieldThenMoveAway_KeepsTheSearchHintsInTheFooter()
    {
        var shown = Show();
        SearchFieldOf(shown).Field.FocusInput();
        shown.Window.Settle();

        shown.Window.Hover(shown.Window.FindControl<Border>("titleBar")!);

        Assert.Equal(SearchWords, Words(shown));
    }

    [AvaloniaFact]
    public void Move_OverTheSearchField_ShowsTheSearchHints()
    {
        var shown = Show();

        shown.Window.Hover(SearchFieldOf(shown));

        Assert.Equal(SearchWords, Words(shown));
    }

    // The headless platform does not give a move over a popup to the window, so the test points the part of the panel directly.
    [AvaloniaFact]
    public void Move_OffTheAddPanelOfTheTree_ShowsNoHints()
    {
        var shown = Show();
        var entry = shown.View.Entries.EntryOf(shown.LayerNode(0))!;
        Assert.True(entry.Focus(NavigationMethod.Tab));
        shown.Window.Settle();
        shown.Tree.ViewCommands.AddAtTargetCommand.Execute(null);
        shown.Window.Settle();
        Assert.True(shown.View.MenuAddPanel.IsOpen);
        var pointer = KeyHintPointer.Of(shown.Window)!;
        pointer.Point(shown.View.MenuAddPanel.List);
        shown.Window.Settle();
        Assert.Null(StripOf(shown).Content);

        pointer.Point(entry);
        shown.Window.Settle();

        Assert.Null(StripOf(shown).Content);
    }

    [AvaloniaFact]
    public void Show_TheFooter_CentersTheEntryAfterTheHints()
    {
        var shown = Show();
        HoverTree(shown);
        var window = shown.Window;
        var strip = StripOf(shown);
        var logEntry = LogEntryOf(shown);
        var footer = FooterOf(shown);
        var padding = (Thickness)window.FindResource("PaddingContent")!;
        var spacing = (double)window.FindResource("SpacingLG")!;

        // With no entry, the entry has no width and the hints get the whole width of the footer.
        Assert.Equal(0, logEntry.DesiredSize.Width, 1);
        Assert.Equal(Right(footer, window) - padding.Right, Right(strip, window), 1);

        shown.ViewModel.Log.Warning("The file is missing.");
        window.Settle();

        var zoneLeft = Right(strip, window) + spacing;
        var zoneRight = Right(footer, window) - padding.Right;
        Assert.Equal(Left(footer, window) + padding.Left, Left(strip, window), 1);
        // The layout rounds the centered entry to the pixel.
        Assert.Equal((zoneLeft + zoneRight) / 2, (Left(logEntry, window) + Right(logEntry, window)) / 2, tolerance: 1.0);
        Assert.True(Left(logEntry, window) > zoneLeft, "The entry is not centered in the rest of the footer.");
        Assert.True(strip.Line.DesiredSize.Width <= strip.Bounds.Width, "The hints do not fit at the left of the entry.");
    }

    [AvaloniaFact]
    public void ShowKeyHints_Off_HidesTheStripAndKeepsTheEntry()
    {
        var shown = Show();
        HoverTree(shown);
        var window = shown.Window;
        var footer = FooterOf(shown);
        var height = (double)window.FindResource("ControlHeightMD")!;
        var padding = (Thickness)window.FindResource("PaddingContent")!;

        shown.ViewModel.Interface.ShowKeyHints = false;
        window.Settle();

        // The footer keeps its height with no hints and no entry.
        Assert.False(StripOf(shown).IsVisible);
        Assert.Equal(height + padding.Top + padding.Bottom, footer.Bounds.Height, 1);

        shown.ViewModel.Log.Warning("The file is missing.");
        window.Settle();

        Assert.True(LogEntryOf(shown).FindControl<Control>("latestEntry")!.IsEffectivelyVisible);
        var center = (Left(footer, window) + padding.Left + Right(footer, window) - padding.Right) / 2;
        Assert.Equal(center, (Left(LogEntryOf(shown), window) + Right(LogEntryOf(shown), window)) / 2, tolerance: 1.0);
        Assert.Equal(height + padding.Top + padding.Bottom, footer.Bounds.Height, 1);

        shown.ViewModel.Interface.ShowKeyHints = true;
        window.Settle();

        Assert.True(StripOf(shown).IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Show_ALongEntry_CutsItsTextAtTheMostWidth()
    {
        var shown = Show();
        shown.Window.Width = 2000;
        shown.Window.Settle();
        HoverTree(shown);
        var maxWidth = (double)shown.Window.FindResource("LogEntryMaxWidth")!;

        shown.ViewModel.Log.Warning(LongEntry);
        shown.Window.Settle();

        var text = LogEntryOf(shown).FindControl<TextBlock>("latestText")!;
        Assert.True(LogEntryOf(shown).Bounds.Width <= maxWidth + 1.0, "The entry is wider than LogEntryMaxWidth.");
        Assert.Contains(text.TextLayout.TextLines, textLine => textLine.HasCollapsed);
    }

    // The Time axis gives the longest list of the curve editor. A window of 700 cuts these hints.
    [AvaloniaFact]
    public void Show_LongHintsAndALongEntry_KeepsTheMinimumWidthOfTheEntry()
    {
        var shown = Show();
        shown.Window.Width = 700;
        shown.Window.Settle();
        var strip = StripOf(shown);
        var minWidth = (double)shown.Window.FindResource("LogEntryMinWidth")!;
        strip.Content = new KeyHintContent("Curve", KeyHintSource.GetHints(new EditorCurve { Axis = CurveAxis.Time })!);
        shown.Window.Settle();
        var line = strip.Line.DesiredSize.Width;

        shown.ViewModel.Log.Warning(LongEntry);
        shown.Window.Settle();

        Assert.True(strip.Bounds.Width < line, $"The hints ({line}) fit in the strip ({strip.Bounds.Width}): the hints are too short for the test.");
        Assert.True(LogEntryOf(shown).Bounds.Width >= minWidth - 1, $"The entry is {LogEntryOf(shown).Bounds.Width} wide.");
        var text = LogEntryOf(shown).FindControl<TextBlock>("latestText")!;
        Assert.Contains(text.TextLayout.TextLines, textLine => textLine.HasCollapsed);
        Assert.True(text.TextLayout.Width <= text.Bounds.Width + 1, $"The text is {text.TextLayout.Width} wide in a box of {text.Bounds.Width}.");
        Assert.True(strip.ClipToBounds);
    }

    [AvaloniaFact]
    public void Move_ThePointerToTheFooter_KeepsTheEntryInPlace()
    {
        var shown = Show();
        HoverTree(shown);
        shown.ViewModel.Log.Warning("The file is missing.");
        shown.Window.Settle();
        var logEntry = LogEntryOf(shown);
        var left = Left(logEntry, shown.Window);
        var width = logEntry.Bounds.Width;

        shown.Window.Hover(FooterOf(shown));

        Assert.Empty(Texts(StripOf(shown)));
        Assert.Equal(0, StripOf(shown).DesiredSize.Width, 1);
        Assert.Equal(left, Left(logEntry, shown.Window), 1);
        Assert.Equal(width, logEntry.Bounds.Width, 1);
    }

    [AvaloniaFact]
    public void Show_TheIdleHints_FitTheFooterOfTheDefaultWindow()
    {
        var shown = Show();
        HoverTree(shown);
        var strip = StripOf(shown);

        Assert.True(strip.Line.DesiredSize.Width <= strip.Bounds.Width,
            $"The idle hints are {strip.Line.DesiredSize.Width} wide, the strip is {strip.Bounds.Width} wide.");
    }

    // The Time axis gives the longest list of the curve editor: it adds the bend.
    [AvaloniaFact]
    public void Show_TheIdleHintsOfTheCurve_FitTheFooterOfTheDefaultWindow()
    {
        var shown = Show();
        var curve = new EditorCurve { Axis = CurveAxis.Time };
        var strip = StripOf(shown);

        strip.Content = new KeyHintContent("Curve", KeyHintSource.GetHints(curve)!);
        shown.Window.Settle();

        Assert.Contains("bend", strip.Content.Hints.Select(hint => hint.Words));
        Assert.True(strip.Line.DesiredSize.Width <= strip.Bounds.Width,
            $"The idle hints of the curve are {strip.Line.DesiredSize.Width} wide, the strip is {strip.Bounds.Width} wide.");
    }

    [AvaloniaFact]
    public void KeyDown_Shift_GivesTheHeldModifiersToTheStrip()
    {
        var shown = Show();
        HoverTree(shown);

        shown.Window.KeyPress(Key.LeftShift, RawInputModifiers.None, PhysicalKey.ShiftLeft, null);
        shown.Window.Settle();
        Assert.Equal(KeyModifiers.Shift, StripOf(shown).HeldModifiers);

        shown.Window.KeyRelease(Key.LeftShift, RawInputModifiers.Shift, PhysicalKey.ShiftLeft, null);
        shown.Window.Settle();
        Assert.Equal(KeyModifiers.None, StripOf(shown).HeldModifiers);
    }

    [AvaloniaFact]
    public void Click_OnTheStrip_TakesNoFocusAndNoClick()
    {
        var shown = Show();
        HoverTree(shown);
        var window = shown.Window;
        var strip = StripOf(shown);

        Assert.False(strip.IsHitTestVisible);
        Assert.All(strip.GetSelfAndVisualDescendants().OfType<InputElement>(), element => Assert.False(element.Focusable));

        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        var center = strip.TranslatePoint(new Point(strip.Bounds.Width / 2, strip.Bounds.Height / 2), window)!.Value;
        var hit = window.InputHitTest(center) as Visual;
        Assert.False(hit is not null && (ReferenceEquals(hit, strip) || strip.IsVisualAncestorOf(hit)));
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        window.Settle();

        var focused = window.FocusManager!.GetFocusedElement() as Visual;
        Assert.False(focused is not null && (ReferenceEquals(focused, strip) || strip.IsVisualAncestorOf(focused)));
    }

    // The bottom of the inspector is empty: no entry is inspected and the content is short.
    [AvaloniaFact]
    public void Move_OverTheEmptyPartOfTheInspector_ShowsTheAreaHints()
    {
        var shown = Show();
        var inspector = shown.Window.GetVisualDescendants().OfType<PanelInspector>().Single();
        var bottom = inspector.TranslatePoint(new Point(inspector.Bounds.Width / 2, inspector.Bounds.Height - 2), shown.Window)!.Value;

        shown.Window.Hover(bottom);

        Assert.Equal(new[] { "area menu", "maximize" }, Words(shown));
    }
}
