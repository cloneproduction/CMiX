// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Tempo;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Positioning;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Tempo
{
    // The settings of the clock source open under their toggle, joined to it, with the end edges in line, and above it when there is no room below.
    public class PanelTempoSettingsPopupTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static double SpacingStitched => (double)Application.Current!.FindResource("SpacingStitched")!;

        // The toggle shows only with a clock source that has settings. The test shows it without a source.
        // The window is as tall as the screen of the test. The top of the view is at the given height.
        private (ToggleButton Toggle, Popup Popup, PopupSurface Surface) ShowOpen(double top)
        {
            var view = new PanelTempo { Width = 380 };
            Canvas.SetTop(view, top);
            windows.Add(new Window { Content = new Canvas { Children = { view } }, Width = 400, Height = 1280 }).Show();
            var toggle = view.FindControl<ToggleButton>("sourceSettingsToggle")!;
            toggle.IsVisible = true;
            Dispatcher.UIThread.RunJobs();

            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            var popup = toggle.GetLogicalDescendants().OfType<Popup>().Single();
            return (toggle, popup, popup.Child!.GetVisualDescendants().OfType<PopupSurface>().First());
        }

        private static Border CardOf(PopupSurface surface) => surface.GetVisualDescendants().OfType<Border>().First(border => border.Name == "PART_Surface");

        [AvaloniaFact]
        public void Open_WithRoomBelow_JoinsTheSettingsUnderTheToggleAtItsEndEdge()
        {
            var (toggle, popup, surface) = ShowOpen(20);

            var card = CardOf(surface);
            Assert.Equal(PopupAlignment.End, PopupAnchoring.GetAlignment(popup));
            Assert.Equal(toggle.PointToScreen(new Point(toggle.Bounds.Width, 0)).X, card.PointToScreen(new Point(card.Bounds.Width, 0)).X);
            Assert.Equal(toggle.PointToScreen(new Point(0, toggle.Bounds.Height)).Y + SpacingStitched, card.PointToScreen(default).Y);
            Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(surface));
            Assert.Equal(CornerSide.Top, toggle.GetVisualDescendants().OfType<BorderPositioned>().First(border => border.Name == "border").Corners);
        }

        [AvaloniaFact]
        public void Open_TheSettings_HaveTheLeastWidthOfAPopup()
        {
            var (_, _, surface) = ShowOpen(20);

            Assert.Equal((double)Application.Current!.FindResource("PopupMinWidth")!, CardOf(surface).Bounds.Width);
        }

        [AvaloniaFact]
        public void Open_TheSettings_AreATabLoopInADropdownFrame()
        {
            var (_, popup, surface) = ShowOpen(20);

            Assert.IsType<DropdownFrame>(popup.Child);
            Assert.True(EditCycle.GetIsLoop(surface.GetVisualDescendants().OfType<PanelClockSourceSettings>().Single()));
        }

        [AvaloniaFact]
        public void Open_WithNoRoomBelow_JoinsTheSettingsAboveTheToggle()
        {
            var (toggle, _, surface) = ShowOpen(1250);

            var card = CardOf(surface);
            Assert.Equal(toggle.PointToScreen(default).Y - SpacingStitched, card.PointToScreen(new Point(0, card.Bounds.Height)).Y, 0.51);
            Assert.Equal(toggle.PointToScreen(new Point(toggle.Bounds.Width, 0)).X, card.PointToScreen(new Point(card.Bounds.Width, 0)).X);
            Assert.Equal(ControlPosition.Top, PositionedControl.GetPosition(surface));
            Assert.Contains(TogglePopup.DropdownUpClass, toggle.Classes);
            Assert.Equal(CornerSide.Bottom, toggle.GetVisualDescendants().OfType<BorderPositioned>().First(border => border.Name == "border").Corners);
        }
    }
}
