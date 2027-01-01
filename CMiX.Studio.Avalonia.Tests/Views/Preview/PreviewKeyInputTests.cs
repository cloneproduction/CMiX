// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Preview.Guides;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Preview;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.UI.Areas;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.KeyHints;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Preview;

// The keys of the Preview in the main window. They act on the panel under the pointer.
public sealed class PreviewKeyInputTests : IDisposable
{
    private const double Step = 1.15;

    private static readonly Size PanelSize = new(400, 300);
    private static readonly PixelSize Image = new(1000, 500);

    private readonly TestWindows windows = new();
    private TreeMainScreen screen = null!;
    private PanelSide left = null!;
    private PanelSide right = null!;

    public void Dispose() => windows.Dispose();

    // The composition uses Output 2. The right panel shows the Preview, and the pointer is over it.
    private void Show(PanelChoice leftChoice)
    {
        screen = TreeMainScreen.Show(windows, panel: leftChoice);
        screen.Composition.SelectedOutput.Value = 2;
        TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Preview, PanelSidePosition.Right);
        screen.Window.Settle();
        left = TestServiceProviderFactory.PanelSideAt(screen.Window, PanelSidePosition.Left);
        right = TestServiceProviderFactory.PanelSideAt(screen.Window, PanelSidePosition.Right);
        foreach (var panel in new[] { left, right })
            GiveImage(panel);

        screen.Window.Hover(right);
        Assert.Same(right, screen.Window.PanelFocus!.Active);
    }

    // With no receiver the view leaves the zoom alone. Another source gives the view a receiver again, and the image goes away.
    private static void GiveImage(PanelSide panel)
    {
        if (panel.GetVisualDescendants().OfType<PanelPreview>().SingleOrDefault() is not { } view)
            return;

        view.DataContext = null;
        panel.PreviewArea!.Zoom.Update(PanelSize, Image, 1);
        panel.PreviewArea!.Zoom.Fit();
        Assert.Equal(0.4, panel.PreviewArea!.Zoom.Scale, 1e-9);
    }

    private PreviewZoom Zoom => right.PreviewArea!.Zoom;

    private void Press(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None) => screen.Window.Press(key, modifiers);

    [AvaloniaTheory]
    [InlineData(PhysicalKey.F, RawInputModifiers.None, PreviewZoomMode.Fit, 0.4)]
    [InlineData(PhysicalKey.F, RawInputModifiers.Shift, PreviewZoomMode.Fill, 0.6)]
    [InlineData(PhysicalKey.Equal, RawInputModifiers.None, PreviewZoomMode.Free, 3 * Step)]
    [InlineData(PhysicalKey.NumPadAdd, RawInputModifiers.None, PreviewZoomMode.Free, 3 * Step)]
    [InlineData(PhysicalKey.Minus, RawInputModifiers.None, PreviewZoomMode.Free, 3 / Step)]
    [InlineData(PhysicalKey.NumPadSubtract, RawInputModifiers.None, PreviewZoomMode.Free, 3 / Step)]
    [InlineData(PhysicalKey.NumPad1, RawInputModifiers.None, PreviewZoomMode.Free, 1)]
    [InlineData(PhysicalKey.NumPad2, RawInputModifiers.None, PreviewZoomMode.Free, 0.5)]
    [InlineData(PhysicalKey.NumPad4, RawInputModifiers.None, PreviewZoomMode.Free, 0.25)]
    [InlineData(PhysicalKey.NumPad2, RawInputModifiers.Control, PreviewZoomMode.Free, 2)]
    [InlineData(PhysicalKey.NumPad4, RawInputModifiers.Control, PreviewZoomMode.Free, 4)]
    public void Press_AZoomKey_ChangesOnlyThePreviewUnderThePointer(PhysicalKey key, RawInputModifiers modifiers, PreviewZoomMode mode, double scale)
    {
        Show(PanelChoice.Tree);
        Zoom.SetScale(3);

        screen.Window.Hover(left);
        Press(key, modifiers);
        Assert.Equal(3, Zoom.Scale);

        screen.Window.Hover(right);
        Press(key, modifiers);
        Assert.Equal(mode, Zoom.Mode);
        Assert.Equal(scale, Zoom.Scale, 1e-9);
    }

    [AvaloniaFact]
    public void Press_FOverTheTree_RevealsTheSelectedEntry()
    {
        Show(PanelChoice.Tree);
        Zoom.SetScale(3);
        screen.Tree.Selection.SelectedNode = screen.LayerNode(1);
        screen.CompositionNode.IsExpanded = false;

        screen.Window.Hover(right);
        Press(PhysicalKey.F);
        Assert.False(screen.CompositionNode.IsExpanded);
        Assert.Equal(PreviewZoomMode.Fit, Zoom.Mode);

        Zoom.SetScale(3);
        screen.Window.Hover(left);
        Press(PhysicalKey.F);
        Assert.True(screen.CompositionNode.IsExpanded);
        Assert.Equal(3, Zoom.Scale);
    }

    [AvaloniaFact]
    public void Press_TheNumbers_ShowsOnlyAUsedOutput()
    {
        Show(PanelChoice.Tree);

        for (var round = 0; round < 2; round++)
        {
            Press(PhysicalKey.Digit2);
            Assert.Equal("Output 2", right.Source);
            Assert.Equal(2, right.PreviewArea!.ShownOutput?.Output);

            foreach (var unused in new[] { PhysicalKey.Digit1, PhysicalKey.Digit3, PhysicalKey.Digit9 })
            {
                Press(unused);
                Assert.Equal("Output 2", right.Source);
            }

            Press(PhysicalKey.Digit0);
            Assert.Null(right.Source);
            Assert.True(right.PreviewArea!.ShowsPreview);
        }
    }

    [AvaloniaFact]
    public void Press_EachNumber_ShowsItsOutput()
    {
        Show(PanelChoice.Tree);
        PhysicalKey[] keys =
        [
            PhysicalKey.Digit1, PhysicalKey.Digit2, PhysicalKey.Digit3, PhysicalKey.Digit4, PhysicalKey.Digit5,
            PhysicalKey.Digit6, PhysicalKey.Digit7, PhysicalKey.Digit8, PhysicalKey.Digit9
        ];

        for (var output = 1; output <= keys.Length; output++)
        {
            screen.Composition.SelectedOutput.Value = output;
            TestServiceProviderFactory.Pump();
            Press(keys[output - 1]);
            Assert.Equal(output, right.PreviewArea!.ShownOutput?.Output);
        }
    }

    [AvaloniaFact]
    public void Press_AHeldPlus_ZoomsAtEachRepeat()
    {
        Show(PanelChoice.Tree);

        for (var repeat = 0; repeat < 3; repeat++)
            screen.Window.KeyPressQwerty(PhysicalKey.Equal, RawInputModifiers.None);
        screen.Window.KeyReleaseQwerty(PhysicalKey.Equal, RawInputModifiers.None);

        Assert.Equal(0.4 * Step * Step * Step, Zoom.Scale, 1e-9);
    }

    [AvaloniaFact]
    public void Press_WithNoImage_ChangesTheModeOnlyWithFitAndFill()
    {
        Show(PanelChoice.Tree);
        Zoom.Update(PanelSize, default, 1);

        foreach (var (modifiers, mode) in new[] { (RawInputModifiers.Shift, PreviewZoomMode.Fill), (RawInputModifiers.None, PreviewZoomMode.Fit) })
        {
            Press(PhysicalKey.F, modifiers);
            foreach (var key in new[] { PhysicalKey.Equal, PhysicalKey.Minus, PhysicalKey.NumPad1 })
                Press(key);
            Assert.Equal(0, Zoom.Scale);
            Assert.Equal(mode, Zoom.Mode);
        }
    }

    [AvaloniaFact]
    public void Press_WithTwoPreviews_ChangesOnlyTheActiveOne()
    {
        Show(PanelChoice.Preview);

        foreach (var (active, other) in new[] { (left, right), (right, left) })
        {
            foreach (var panel in new[] { left, right })
            {
                panel.Source = null;
                GiveImage(panel);
                panel.PreviewArea!.Zoom.SetScale(3);
            }

            screen.Window.Hover(active);

            Press(PhysicalKey.NumPad1);
            Assert.Equal(1, active.PreviewArea!.Zoom.Scale);
            Assert.Equal(3, other.PreviewArea!.Zoom.Scale);

            Press(PhysicalKey.Digit2);
            Assert.Equal("Output 2", active.Source);
            Assert.Null(other.Source);
        }
    }

    [AvaloniaFact]
    public void Press_InATextBoxOfThePreviewPanel_ChangesNothing()
    {
        Show(PanelChoice.Tree);
        Zoom.SetScale(3);
        var box = new TextBox();
        var view = right.GetVisualDescendants().OfType<PanelPreview>().Single();
        ((Panel)view.Content!).Children.Add(box);
        screen.Window.Settle();
        box.Focus();
        screen.Window.Settle();
        Assert.Same(right, screen.Window.PanelFocus!.Active);
        Assert.True(box.IsFocused);

        Press(PhysicalKey.F);
        Press(PhysicalKey.Digit2);

        Assert.Equal(3, Zoom.Scale);
        Assert.Null(right.Source);
    }

    [AvaloniaFact]
    public void Press_WithTheZoomMenuOpen_ChangesNothingUntilItCloses()
    {
        Show(PanelChoice.Tree);
        Zoom.SetScale(3);
        var button = right.GetVisualDescendants().OfType<Button>().Single(part => part.Name == "zoomButton");
        screen.Window.Click(button);
        Assert.True(button.Flyout!.IsOpen);

        Press(PhysicalKey.F);
        Press(PhysicalKey.Digit2);
        Assert.Equal(3, Zoom.Scale);
        Assert.Null(right.Source);

        button.Flyout.Hide();
        screen.Window.Settle();
        screen.Window.Hover(right);
        Press(PhysicalKey.F);
        Assert.Equal(PreviewZoomMode.Fit, Zoom.Mode);
    }

    [AvaloniaFact]
    public void Press_DuringADragOfTheImage_LeavesOnlyEscape()
    {
        Show(PanelChoice.Tree);
        Zoom.SetScale(3);
        var before = Zoom.ImageRect;
        var start = screen.Window.CenterOf(right);
        screen.Window.MouseDown(start, MouseButton.Middle);
        screen.Window.MouseMove(start + new Vector(30, 20), RawInputModifiers.MiddleMouseButton);
        var dragged = Zoom.ImageRect;
        Assert.NotEqual(before, dragged);

        Press(PhysicalKey.F);
        Assert.Equal(dragged, Zoom.ImageRect);

        Press(PhysicalKey.Escape);
        Assert.Equal(before, Zoom.ImageRect);
        screen.Window.MouseUp(start, MouseButton.Middle);
    }

    private static Popup ViewPopupOf(PanelSide panel) =>
        panel.GetVisualDescendants().OfType<ToggleButtonPopup>().Single(part => part.Name == "viewToggle").GetLogicalDescendants().OfType<Popup>().Single();

    private void PressZ()
    {
        Press(PhysicalKey.Z);
        Assert.True(ViewPopupOf(right).IsOpen);
    }

    [AvaloniaTheory]
    [InlineData(PhysicalKey.R, PreviewChannel.Red)]
    [InlineData(PhysicalKey.G, PreviewChannel.Green)]
    [InlineData(PhysicalKey.B, PreviewChannel.Blue)]
    [InlineData(PhysicalKey.A, PreviewChannel.Alpha)]
    public void Press_ZThenALetterTwoTimes_ShowsTheChannelThenAll(PhysicalKey letter, PreviewChannel channel)
    {
        Show(PanelChoice.Tree);

        foreach (var expected in new[] { channel, PreviewChannel.All, channel })
        {
            PressZ();
            Press(letter);
            Assert.Equal(expected, right.PreviewArea!.Channel);
            Assert.False(ViewPopupOf(right).IsOpen);
        }
    }

    // The pointer goes over the whole image, far from the button.
    [AvaloniaFact]
    public void Press_ALetterAfterAMoveOverTheImage_FindsThePopupOpen()
    {
        Show(PanelChoice.Tree);
        var view = right.GetVisualDescendants().OfType<PanelPreview>().Single();
        var corner = view.TranslatePoint(new Point(10, view.Bounds.Height - 10), screen.Window)!.Value;
        screen.Window.Hover(corner);
        PressZ();

        foreach (var point in new[] { corner + new Vector(40, -20), screen.Window.CenterOf(view), corner })
        {
            screen.Window.Hover(point);
            Assert.True(ViewPopupOf(right).IsOpen);
        }

        Press(PhysicalKey.A);
        Assert.Equal(PreviewChannel.Alpha, right.PreviewArea!.Channel);
        Assert.False(ViewPopupOf(right).IsOpen);
    }

    [AvaloniaFact]
    public void Press_Escape_ClosesTheViewAndKeepsTheChannel()
    {
        Show(PanelChoice.Tree);
        right.PreviewArea!.Channel = PreviewChannel.Green;

        for (var round = 0; round < 2; round++)
        {
            PressZ();
            Press(PhysicalKey.Escape);
            Assert.False(ViewPopupOf(right).IsOpen);
            Assert.Equal(PreviewChannel.Green, right.PreviewArea!.Channel);
        }

        PressZ();
    }

    [AvaloniaFact]
    public void Press_ZAfterAPressOutsideAndAfterEscape_OpensTheViewAgain()
    {
        Show(PanelChoice.Tree);
        var view = right.GetVisualDescendants().OfType<PanelPreview>().Single();
        var outside = view.TranslatePoint(new Point(10, view.Bounds.Height - 10), screen.Window)!.Value;

        for (var round = 0; round < 2; round++)
        {
            PressZ();
            Assert.True(right.PreviewArea!.IsViewOpen);
            screen.Window.Click(outside);
            AssertClosed();

            PressZ();
            Assert.True(right.PreviewArea!.IsViewOpen);
            Press(PhysicalKey.Escape);
            AssertClosed();
        }

        void AssertClosed()
        {
            Assert.False(ViewPopupOf(right).IsOpen);
            Assert.False(right.PreviewArea!.IsViewOpen);
        }
    }

    [AvaloniaFact]
    public void Press_ALetterAfterAClickOnAChannel_StillPicks()
    {
        Show(PanelChoice.Tree);
        PressZ();
        PopupMouse.ClickEntry(ViewPopupOf(right).Child!.GetVisualDescendants().OfType<ListBoxItem>().ElementAt(1));
        Assert.Equal(PreviewChannel.Red, right.PreviewArea!.Channel);
        Assert.True(ViewPopupOf(right).IsOpen);

        Press(PhysicalKey.B);
        Assert.Equal(PreviewChannel.Blue, right.PreviewArea!.Channel);
        Assert.False(ViewPopupOf(right).IsOpen);
    }

    private const RawInputModifiers ShiftAlt = RawInputModifiers.Shift | RawInputModifiers.Alt;

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Press_ShiftAltZTwoTimes_HidesAndShowsTheGuidesAndKeepsTheView(bool isViewOpen)
    {
        Show(PanelChoice.Preview);
        right.PreviewArea!.Guides.Shown.Add(PreviewGuide.Thirds);
        if (isViewOpen)
            PressZ();

        foreach (var hides in new[] { true, false, true, false })
        {
            Press(PhysicalKey.Z, ShiftAlt);
            Assert.Equal(hides, right.PreviewArea!.Guides.IsHidden);
            Assert.False(left.PreviewArea!.Guides.IsHidden);
            Assert.Equal(isViewOpen, ViewPopupOf(right).IsOpen);
        }

        Assert.Equal([PreviewGuide.Thirds], right.PreviewArea!.Guides.Shown);
    }

    [AvaloniaFact]
    public void Press_ShiftAltZWithNoGuide_StillHides()
    {
        Show(PanelChoice.Tree);

        Press(PhysicalKey.Z, ShiftAlt);
        Assert.True(right.PreviewArea!.Guides.IsHidden);

        screen.Window.Hover(left);
        Press(PhysicalKey.Z, ShiftAlt);
        Assert.True(right.PreviewArea!.Guides.IsHidden);
    }

    [AvaloniaTheory]
    [InlineData(PhysicalKey.A, PreviewChannel.Alpha)]
    [InlineData(PhysicalKey.R, PreviewChannel.Red)]
    [InlineData(PhysicalKey.Escape, PreviewChannel.All)]
    public void Press_AKeyOfTheViewAfterAClickOnAGuide_WorksAndKeepsTheGuide(PhysicalKey key, PreviewChannel channel)
    {
        Show(PanelChoice.Tree);
        PressZ();
        var guides = ViewPopupOf(right).Child!.GetVisualDescendants().OfType<ListBox>().Single(list => list.Name == "guideList");
        PopupMouse.ClickEntry(guides.ContainerFromIndex((int)PreviewGuide.Thirds)!);
        Assert.Equal([PreviewGuide.Thirds], right.PreviewArea!.Guides.Shown);

        // A list with the focus moves its selection with an arrow, and Ctrl+A selects each entry.
        Press(PhysicalKey.ArrowDown);
        Press(PhysicalKey.A, RawInputModifiers.Control);
        Press(PhysicalKey.Z, ShiftAlt);
        Assert.True(right.PreviewArea!.Guides.IsHidden);
        Assert.True(ViewPopupOf(right).IsOpen);

        Press(key);
        Assert.Equal(channel, right.PreviewArea!.Channel);
        Assert.False(ViewPopupOf(right).IsOpen);
        Assert.Equal([PreviewGuide.Thirds], right.PreviewArea!.Guides.Shown);
    }

    [AvaloniaFact]
    public void Press_ALetterWithTheViewClosed_ChangesNothing()
    {
        Show(PanelChoice.Tree);
        right.PreviewArea!.Channel = PreviewChannel.Green;

        foreach (var letter in new[] { PhysicalKey.R, PhysicalKey.G, PhysicalKey.B, PhysicalKey.A })
        {
            Press(letter);
            Assert.Equal(PreviewChannel.Green, right.PreviewArea!.Channel);
        }
    }

    [AvaloniaTheory]
    [InlineData(RawInputModifiers.Control)]
    [InlineData(RawInputModifiers.Shift)]
    [InlineData(RawInputModifiers.Alt)]
    public void Press_ALetterWithAModifier_ChangesNoChannel(RawInputModifiers modifiers)
    {
        Show(PanelChoice.Tree);
        PressZ();

        Press(PhysicalKey.B, modifiers);

        Assert.Equal(PreviewChannel.All, right.PreviewArea!.Channel);
        Assert.True(ViewPopupOf(right).IsOpen);
    }

    [AvaloniaFact]
    public void Press_AnotherKeyWithTheViewOpen_ChangesNothing()
    {
        Show(PanelChoice.Tree);
        Zoom.SetScale(3);
        PressZ();

        foreach (var key in new[] { PhysicalKey.F, PhysicalKey.Digit2, PhysicalKey.Z })
            Press(key);

        Assert.Equal(3, Zoom.Scale);
        Assert.Null(right.Source);
        Assert.True(ViewPopupOf(right).IsOpen);
    }

    [AvaloniaFact]
    public void Press_TheViewKeysWithTwoPreviews_ChangeOnlyTheActiveOne()
    {
        Show(PanelChoice.Preview);

        foreach (var (active, other) in new[] { (left, right), (right, left) })
        {
            left.PreviewArea!.Channel = right.PreviewArea!.Channel = PreviewChannel.All;
            screen.Window.Hover(active);

            Press(PhysicalKey.Z);
            Assert.True(ViewPopupOf(active).IsOpen);
            Assert.False(ViewPopupOf(other).IsOpen);

            Press(PhysicalKey.R);
            Assert.Equal(PreviewChannel.Red, active.PreviewArea!.Channel);
            Assert.Equal(PreviewChannel.All, other.PreviewArea!.Channel);
        }
    }

    [AvaloniaFact]
    public void Press_ALetterWithTheViewOfAnotherPanelOpen_ChangesNoChannel()
    {
        Show(PanelChoice.Preview);
        left.PreviewArea!.IsViewOpen = true;
        screen.Window.Settle();
        Assert.Same(right, screen.Window.PanelFocus!.Active);

        Press(PhysicalKey.R);

        Assert.Equal(PreviewChannel.All, left.PreviewArea!.Channel);
        Assert.Equal(PreviewChannel.All, right.PreviewArea!.Channel);
        Assert.True(ViewPopupOf(left).IsOpen);
    }

    [AvaloniaFact]
    public void View_OfAPanelThatChangesOrLeaves_Closes()
    {
        Show(PanelChoice.Tree);
        Popup popup;

        for (var round = 0; round < 2; round++)
        {
            PressZ();
            popup = ViewPopupOf(right);
            TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Log, PanelSidePosition.Right);
            screen.Window.Settle();
            AssertClosed();

            TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Preview, PanelSidePosition.Right);
            screen.Window.Settle();
            popup = ViewPopupOf(right);
            AssertClosed();
            screen.Window.Hover(right);
        }

        PressZ();
        popup = ViewPopupOf(right);
        screen.Window.Content = null;
        screen.Window.Settle();
        AssertClosed();

        void AssertClosed()
        {
            Assert.False(popup.IsOpen);
            Assert.False(right.PreviewArea!.IsViewOpen);
            Assert.False(KeyHintPointer.Of(screen.Window)!.IsHeld);
        }
    }

    // Hides or shows all the areas. The hidden panel stays the active one.
    private void SetAreasVisible(bool isVisible)
    {
        screen.Window.FindControl<PanelAreas>("panelAreas")!.IsVisible = isVisible;
        screen.Window.Settle();
        Assert.Same(right, screen.Window.PanelFocus!.Active);
        Assert.Equal(isVisible, right.IsEffectivelyVisible);
    }

    private List<bool> RecordHandled()
    {
        var handled = new List<bool>();
        screen.Window.AddHandler(InputElement.KeyDownEvent, (_, e) => handled.Add(e.Handled), RoutingStrategies.Bubble, handledEventsToo: true);
        return handled;
    }

    [AvaloniaFact]
    public void Press_WhileThePanelIsHidden_ChangesNothingAndLeavesTheKey()
    {
        Show(PanelChoice.Tree);
        var handled = RecordHandled();

        for (var round = 0; round < 2; round++)
        {
            Zoom.SetScale(3);
            SetAreasVisible(false);
            Press(PhysicalKey.NumPad1);
            Assert.Equal(3, Zoom.Scale);

            SetAreasVisible(true);
            Press(PhysicalKey.NumPad1);
            Assert.Equal(1, Zoom.Scale);
        }

        Assert.Equal([false, true, false, true], handled);
    }

    [AvaloniaFact]
    public void Press_WhileThePanelIsHiddenWithTheViewOpen_ChangesNothingAndLeavesTheKey()
    {
        Show(PanelChoice.Tree);
        var handled = RecordHandled();

        for (var round = 0; round < 2; round++)
        {
            right.PreviewArea!.Channel = PreviewChannel.All;
            PressZ();
            SetAreasVisible(false);
            right.PreviewArea!.IsViewOpen = true;
            handled.Clear();
            Press(PhysicalKey.R);
            Press(PhysicalKey.Escape);
            Press(PhysicalKey.Z, ShiftAlt);
            Assert.Equal([false, false, false], handled);
            Assert.Equal(PreviewChannel.All, right.PreviewArea!.Channel);
            Assert.False(right.PreviewArea!.Guides.IsHidden);

            SetAreasVisible(true);
            right.PreviewArea!.IsViewOpen = true;
            screen.Window.Settle();
            Press(PhysicalKey.R);
            Assert.Equal(PreviewChannel.Red, right.PreviewArea!.Channel);
            Assert.False(ViewPopupOf(right).IsOpen);
        }
    }

    [AvaloniaFact]
    public void Press_AChangedGesture_RunsAndTheOldOneDoesNot()
    {
        Show(PanelChoice.Tree);
        Zoom.SetScale(3);
        screen.ViewModel.Shortcuts.Set("Preview.Fit", new KeyGesture(Key.J, KeyModifiers.Control));

        Press(PhysicalKey.F);
        Assert.Equal(3, Zoom.Scale);

        Press(PhysicalKey.J, RawInputModifiers.Control);
        Assert.Equal(PreviewZoomMode.Fit, Zoom.Mode);
    }

    [AvaloniaFact]
    public void Hints_OfThePreview_FollowTheMapAndFitTheFooter()
    {
        Show(PanelChoice.Tree);
        var strip = screen.Window.FindControl<KeyHintStrip>("hintStrip")!;

        IReadOnlyList<KeyHint> Hints() => strip.Content!.Hints;

        Assert.Equal(["fit", "fill", "zoom", "preview", "output 1"], Hints().Select(hint => hint.Words));
        Assert.Equal(["F", "Shift+F"], Hints().Take(2).SelectMany(hint => hint.Keys));
        Assert.Equal(["0", "1"], Hints().Skip(3).SelectMany(hint => hint.Keys));
        Assert.True(strip.Line.DesiredSize.Width <= strip.Bounds.Width, $"The hints need {strip.Line.DesiredSize.Width} of {strip.Bounds.Width}.");

        screen.ViewModel.Shortcuts.Set("Preview.Fit", new KeyGesture(Key.J));
        screen.ViewModel.Shortcuts.Set("Preview.Fill", null);

        Assert.Equal(["fit", "zoom", "preview", "output 1"], Hints().Select(hint => hint.Words));
        Assert.Equal("J", Hints()[0].Keys.Single());
    }
}
