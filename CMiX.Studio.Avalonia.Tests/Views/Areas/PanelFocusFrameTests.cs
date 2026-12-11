using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Areas;
using CMiX.Studio.Avalonia.Windows;
using CMiX.UI.Areas;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeTestScreen;

namespace CMiX.Studio.Avalonia.Tests.Views.Areas
{
    // The active area shows a white frame all around. The active area is a state: it stays when the focus leaves the panel, and
    // another panel takes it over. The panel under the pointer shows a subtle frame.
    public class PanelFocusFrameTests : IDisposable
    {
        private sealed record Scene(CMiX.Studio.Avalonia.Views.Windows.MainWindow Window, Main ViewModel, PanelSide Left, PanelSide Right)
        {
            public ComboBox RightPicker => Right.FindControl<ComboBox>("picker")!;
        }

        private readonly TestWindows windows = new();

        public void Dispose()
        {
            windows.Dispose();
            Dispatcher.UIThread.RunJobs();
        }

        // The tree on the left, the tabs on the right. One composition with one layer. No control has the focus yet.
        private Scene Show()
        {
            var (_, window, viewModel) = TreeMainScreen.Show(windows, layers: 1);

            var hosts = TestServiceProviderFactory.SidePanelsFromLeftToRight(window);
            Settle(window);
            return new Scene(window, viewModel, hosts[0], hosts[1]);
        }

        private static Border SurfaceOf(PanelSide host) => host.FindControl<Border>("surface")!;

        private static Point CenterOf(Control control, Window window) =>
            control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

        // The point of the bar of the panel between its picker and its end: a press there takes no focus of its own.
        private static Point EmptyPointOfTheBar(PanelSide host, Window window)
        {
            var bar = host.FindControl<Border>("bar")!;
            var picker = host.FindControl<ComboBox>("picker")!;
            return bar.TranslatePoint(new Point((picker.Bounds.Right + bar.Bounds.Width) / 2, bar.Bounds.Height / 2), window)!.Value;
        }

        // The active frame is OutlineActiveBrush, as thick as OutlineThickness on every side.
        private static void AssertActive(PanelSide host)
        {
            var surface = SurfaceOf(host);
            Assert.True(host.Classes.Contains("active"));
            Assert.Same(host.FindResource("OutlineActiveBrush"), surface.BorderBrush);
            Assert.Equal((Thickness)host.FindResource("OutlineThickness")!, surface.BorderThickness);
        }

        private static void AssertHover(PanelSide host)
        {
            Assert.False(host.Classes.Contains("active"));
            Assert.Same(host.FindResource("OutlineHoverBrush"), SurfaceOf(host).BorderBrush);
        }

        private static void AssertRest(PanelSide host)
        {
            Assert.False(host.Classes.Contains("active"));
            Assert.Same(host.FindResource("OutlinePanelBrush"), SurfaceOf(host).BorderBrush);
        }

        [AvaloniaFact]
        public void Frame_TheFirstPanel_IsActiveAtTheStart()
        {
            var screen = Show();

            AssertActive(screen.Left);
            AssertRest(screen.Right);
        }

        [AvaloniaFact]
        public void Frame_AfterTheFocusLeavesForTheWindow_StaysOnTheActivePanel()
        {
            var screen = Show();
            screen.RightPicker.Focus();
            Settle(screen.Window);
            AssertActive(screen.Right);

            screen.Window.Focus();
            Settle(screen.Window);

            Assert.False(screen.Window.FocusManager!.GetFocusedElement() is Visual focused && screen.Right.IsVisualAncestorOf(focused));
            AssertActive(screen.Right);
            AssertRest(screen.Left);
        }

        [AvaloniaFact]
        public void Frame_PointerOverAnotherPanel_ShowsTheHoverFrameAndKeepsTheActiveFrame()
        {
            var screen = Show();

            screen.Window.MouseMove(CenterOf(screen.Right, screen.Window));
            Settle(screen.Window);

            AssertActive(screen.Left);
            AssertHover(screen.Right);
        }

        [AvaloniaFact]
        public void Frame_PointerOverTheActivePanel_KeepsTheActiveFrame()
        {
            var screen = Show();

            screen.Window.MouseMove(CenterOf(screen.Left, screen.Window));
            Settle(screen.Window);

            Assert.True(screen.Left.IsPointerOver);
            AssertActive(screen.Left);
            AssertRest(screen.Right);
        }

        [AvaloniaFact]
        public void Press_InAnotherPanel_MovesTheActiveFrame()
        {
            var screen = Show();
            var point = EmptyPointOfTheBar(screen.Right, screen.Window);

            screen.Window.MouseDown(point, MouseButton.Left);
            screen.Window.MouseUp(point, MouseButton.Left);
            Settle(screen.Window);

            AssertActive(screen.Right);
            AssertRest(screen.Left);
        }

        [AvaloniaFact]
        public void CloseArea_TheActiveOne_MakesTheFirstPanelActive()
        {
            var screen = Show();
            screen.RightPicker.Focus();
            Settle(screen.Window);
            AssertActive(screen.Right);
            var areas = screen.Window.GetVisualDescendants().OfType<PanelAreas>().Single();
            var rightArea = screen.ViewModel.Areas.Leaves().Single(leaf => ReferenceEquals(areas.HostOf(leaf)?.Child, screen.Right));

            screen.ViewModel.Areas.CloseArea(rightArea);
            Settle(screen.Window);

            Assert.Null(screen.Right.GetVisualRoot());
            AssertActive(screen.Left);
            Assert.Same(screen.Left, screen.Window.PanelFocus!.Panels()[0]);
        }
    }
}
