// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Preview;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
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
        panel.PreviewViewSettings.Zoom.Update(PanelSize, Image, 1);
        panel.PreviewViewSettings.Zoom.Fit();
        Assert.Equal(0.4, panel.PreviewViewSettings.Zoom.Scale, 1e-9);
    }

    private PreviewZoom Zoom => right.PreviewViewSettings.Zoom;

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
            Assert.Equal(2, right.ShownOutputSource?.Output);

            foreach (var unused in new[] { PhysicalKey.Digit1, PhysicalKey.Digit3, PhysicalKey.Digit9 })
            {
                Press(unused);
                Assert.Equal("Output 2", right.Source);
            }

            Press(PhysicalKey.Digit0);
            Assert.Null(right.Source);
            Assert.True(right.ShowsPreview);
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
            Assert.Equal(output, right.ShownOutputSource?.Output);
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
    public void Press_WithNoImage_KeepsTheMode()
    {
        Show(PanelChoice.Tree);
        Zoom.Fill();
        Zoom.Update(PanelSize, default, 1);

        foreach (var key in new[] { PhysicalKey.F, PhysicalKey.Equal, PhysicalKey.Minus, PhysicalKey.NumPad1 })
            Press(key);
        Assert.Equal(0, Zoom.Scale);

        Zoom.Update(PanelSize, Image, 1);
        Assert.Equal(PreviewZoomMode.Fill, Zoom.Mode);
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
                panel.PreviewViewSettings.Zoom.SetScale(3);
            }

            screen.Window.Hover(active);

            Press(PhysicalKey.NumPad1);
            Assert.Equal(1, active.PreviewViewSettings.Zoom.Scale);
            Assert.Equal(3, other.PreviewViewSettings.Zoom.Scale);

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
