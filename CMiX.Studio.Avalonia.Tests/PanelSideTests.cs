// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Menus;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // PanelSide: Ctrl and the wheel over the picker button move the choice of the panel by one item. A plain wheel keeps the choice.
    // A right click on the bar opens the Area menu. A right click on the picker does not.
    public class PanelSideTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private sealed record Screen(Views.MainWindow Window, MainViewModel ViewModel, PanelSide Left)
        {
            public PanelChoice LeftChoice => TestServiceProviderFactory.ChoiceAt(ViewModel, PanelSidePosition.Left);
        }

        private Screen Show(PanelChoice choice)
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            TestServiceProviderFactory.ShowChoice(viewModel, choice, PanelSidePosition.Left);
            var left = TestServiceProviderFactory.PanelSideAt(window, PanelSidePosition.Left);
            return new Screen(window, viewModel, left);
        }

        private static void WheelOverPicker(Screen screen, RawInputModifiers modifiers, double delta)
        {
            var picker = screen.Left.FindControl<ComboBox>("picker")!;
            var point = picker.TranslatePoint(new Point(picker.Bounds.Width / 2, picker.Bounds.Height / 2), screen.Window)!.Value;
            screen.Window.MouseMove(point);
            screen.Window.MouseWheel(point, new Vector(0, delta), modifiers);
            TestServiceProviderFactory.Pump();
        }

        [AvaloniaFact]
        public void Wheel_CtrlDownOverThePicker_ShowsTheNextChoice()
        {
            var screen = Show(PanelChoice.Tabs);

            WheelOverPicker(screen, RawInputModifiers.Control, -1);

            Assert.Same(PanelChoice.Assets, screen.LeftChoice);
            Assert.Single(screen.Left.GetVisualDescendants().OfType<AssetManager>());
        }

        [AvaloniaFact]
        public void Wheel_CtrlUpOverThePicker_ShowsTheChoiceBefore()
        {
            var screen = Show(PanelChoice.Tabs);

            WheelOverPicker(screen, RawInputModifiers.Control, 1);

            Assert.Same(PanelChoice.Tree, screen.LeftChoice);
        }

        private static void RightClick(Screen screen, Control control, Point local)
        {
            var point = control.TranslatePoint(local, screen.Window)!.Value;
            screen.Window.MouseMove(point);
            TestServiceProviderFactory.Pump();
            screen.Window.MouseDown(point, MouseButton.Right);
            TestServiceProviderFactory.Pump();
            screen.Window.MouseUp(point, MouseButton.Right);
            TestServiceProviderFactory.Pump();
        }

        [AvaloniaFact]
        public void RightClick_OnTheBar_OpensTheAreaMenu()
        {
            var screen = Show(PanelChoice.Tabs);
            var bar = screen.Left.FindControl<Border>("bar")!;

            RightClick(screen, bar, new Point(bar.Bounds.Width * 3 / 4, bar.Bounds.Height / 2));

            var menu = Assert.IsType<ContextMenu>(bar.ContextMenu);
            Assert.True(menu.IsOpen);
            var first = menu.ItemsSource!.OfType<MenuItem>().First(row => MenuAnchor.GetId(row) != null);
            Assert.Equal("Vertical Split", first.Header);
            menu.Close();
        }

        [AvaloniaFact]
        public void RightClick_OnThePicker_OpensTheAreaMenu()
        {
            var screen = Show(PanelChoice.Tree);
            var bar = screen.Left.FindControl<Border>("bar")!;
            var picker = screen.Left.FindControl<ComboBox>("picker")!;

            RightClick(screen, picker, new Point(picker.Bounds.Width / 2, picker.Bounds.Height / 2));

            var menu = Assert.IsType<ContextMenu>(bar.ContextMenu);
            Assert.True(menu.IsOpen);
            menu.Close();
        }

        [AvaloniaFact]
        public void Wheel_PlainOverThePicker_KeepsTheChoice()
        {
            var screen = Show(PanelChoice.Tabs);

            WheelOverPicker(screen, RawInputModifiers.None, -1);

            Assert.Same(PanelChoice.Tabs, screen.LeftChoice);
        }
    }
}
