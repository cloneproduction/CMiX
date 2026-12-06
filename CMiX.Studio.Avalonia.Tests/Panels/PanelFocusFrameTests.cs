using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Areas;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeTestScreen;

namespace CMiX.Studio.Avalonia.Tests.Panels
{
    // The panel with the keyboard focus shows a white frame all around. The frame stays on while a popup of the panel is open.
    public class PanelFocusFrameTests : IDisposable
    {
        private sealed record Scene(Views.Windows.MainWindow Window, Main ViewModel, PanelSide Left, PanelSide Right)
        {
            public ProjectTree Tree => ViewModel.ProjectTree;
            public PanelProjectTree View => Left.GetVisualDescendants().OfType<PanelProjectTree>().Single();
            public TreeNode LayerNode => Tree.CompositionNodes()[0].Children[0].Children[0];
        }

        private Scene? screen;
        private readonly TestWindows windows = new();

        public void Dispose()
        {
            if (screen == null)
                return;

            screen.View.Menu?.Close();
            screen.View.MenuAddPanel.Close();
            windows.Dispose();
            Dispatcher.UIThread.RunJobs();
        }

        // The tree on the left, the tabs on the right. One composition with one layer. The focus is on the layer entry.
        private Scene Show()
        {
            var (_, window, viewModel) = TreeMainScreen.Show(windows, layers: 1);

            var hosts = TestServiceProviderFactory.SidePanelsFromLeftToRight(window);
            screen = new Scene(window, viewModel, hosts[0], hosts[1]);
            screen.Tree.SelectedNode = screen.LayerNode;
            Settle(window);
            screen.View.Entries.EntryOf(screen.LayerNode)!.Focus();
            Settle(window);
            return screen;
        }

        private static Border SurfaceOf(PanelSide host) => host.FindControl<Border>("surface")!;

        // The frame is OutlinePanelActiveBrush, white, as thick as OutlineThickness on every side.
        private static void AssertFrameOn(PanelSide host)
        {
            var surface = SurfaceOf(host);
            Assert.Same(host.FindResource("OutlinePanelActiveBrush"), surface.BorderBrush);
            Assert.Equal(Colors.White, ((ISolidColorBrush)surface.BorderBrush!).Color);
            Assert.Equal((Thickness)host.FindResource("OutlineThickness")!, surface.BorderThickness);
        }

        private static void AssertFrameOff(PanelSide host) => Assert.Same(host.FindResource("OutlinePanelBrush"), SurfaceOf(host).BorderBrush);

        [AvaloniaFact]
        public void FocusFrame_FocusInTree_ShowsTheFrameOfTheTreePanelOnly()
        {
            var screen = Show();

            AssertFrameOn(screen.Left);
            AssertFrameOff(screen.Right);
        }

        [AvaloniaFact]
        public void FocusFrame_FocusInOtherPanel_MovesTheFrameToThatPanel()
        {
            var screen = Show();

            screen.Right.FindControl<ComboBox>("picker")!.Focus();
            Settle(screen.Window);

            AssertFrameOff(screen.Left);
            AssertFrameOn(screen.Right);
        }

        [AvaloniaFact]
        public void FocusFrame_TreeContextMenuOpen_KeepsTheFrameOfTheTreePanel()
        {
            var screen = Show();

            screen.Window.Press(PhysicalKey.W);

            Assert.True(screen.View.Menu?.IsOpen);
            AssertFrameOn(screen.Left);
            AssertFrameOff(screen.Right);

            screen.View.Menu!.Close();
            screen.Right.FindControl<ComboBox>("picker")!.Focus();
            Settle(screen.Window);

            AssertFrameOff(screen.Left);
            AssertFrameOn(screen.Right);
        }

        [AvaloniaFact]
        public void FocusFrame_AddPanelOpen_KeepsTheFrameOfTheTreePanel()
        {
            var screen = Show();

            screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);

            Assert.True(screen.View.MenuAddPanel.IsOpen);
            AssertFrameOn(screen.Left);
            AssertFrameOff(screen.Right);

            screen.View.MenuAddPanel.Close();
            screen.Right.FindControl<ComboBox>("picker")!.Focus();
            Settle(screen.Window);

            AssertFrameOff(screen.Left);
        }
    }
}
