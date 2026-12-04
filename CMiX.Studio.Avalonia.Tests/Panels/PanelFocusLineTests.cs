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
using CMiX.Studio.Avalonia.ViewModels.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Areas;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeTestScreen;

namespace CMiX.Studio.Avalonia.Tests.Panels
{
    // The panel with the keyboard focus shows a 2 px accent line under its header. The line stays on while a popup of the panel is open.
    public class PanelFocusLineTests : IDisposable
    {
        private sealed record Scene(Views.Windows.MainWindow Window, MainViewModel ViewModel, PanelSide Left, PanelSide Right)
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

        // The tree on the left, the tabs on the right. One composition with one layer. The focus is on the layer row.
        private Scene Show()
        {
            var (_, window, viewModel) = TreeMainScreen.Show(windows, layers: 1);

            var hosts = TestServiceProviderFactory.SidePanelsFromLeftToRight(window);
            screen = new Scene(window, viewModel, hosts[0], hosts[1]);
            screen.Tree.SelectedNode = screen.LayerNode;
            Settle(window);
            screen.View.Rows.RowOf(screen.LayerNode)!.Focus();
            Settle(window);
            return screen;
        }

        private static Border LineOf(PanelSide host) => host.FindControl<Border>("focusLine")!;

        // The line is shown, as thick as SplitterIndicatorSize, in AccentBrush, and at the bottom of the bar.
        private static void AssertLineOn(PanelSide host)
        {
            var line = LineOf(host);
            var bar = host.FindControl<Border>("bar")!;
            Assert.True(line.IsEffectivelyVisible);
            Assert.Equal((double)host.FindResource("SplitterIndicatorSize")!, line.Bounds.Height);
            Assert.Equal(2, line.Bounds.Height);
            Assert.Same(host.FindResource("AccentBrush"), line.Background);
            Assert.Equal(((ISolidColorBrush)host.FindResource("AccentBrush")!).Color, ((ISolidColorBrush)line.Background!).Color);
            Assert.Equal(bar.TranslatePoint(new Point(0, bar.Bounds.Height), host)!.Value.Y, line.TranslatePoint(new Point(0, line.Bounds.Height), host)!.Value.Y);
            Assert.Equal(bar.Bounds.Width, line.Bounds.Width);
        }

        private static void AssertLineOff(PanelSide host) => Assert.False(LineOf(host).IsEffectivelyVisible);

        [AvaloniaFact]
        public void FocusLine_FocusInTree_ShowsTheLineOfTheTreePanelOnly()
        {
            var screen = Show();

            AssertLineOn(screen.Left);
            AssertLineOff(screen.Right);
        }

        [AvaloniaFact]
        public void FocusLine_FocusInOtherPanel_MovesTheLineToThatPanel()
        {
            var screen = Show();

            screen.Right.FindControl<ComboBox>("picker")!.Focus();
            Settle(screen.Window);

            AssertLineOff(screen.Left);
            AssertLineOn(screen.Right);
        }

        [AvaloniaFact]
        public void FocusLine_TreeContextMenuOpen_KeepsTheLineOfTheTreePanel()
        {
            var screen = Show();

            screen.Window.Press(PhysicalKey.W);

            Assert.True(screen.View.Menu?.IsOpen);
            AssertLineOn(screen.Left);
            AssertLineOff(screen.Right);

            screen.View.Menu!.Close();
            screen.Right.FindControl<ComboBox>("picker")!.Focus();
            Settle(screen.Window);

            AssertLineOff(screen.Left);
            AssertLineOn(screen.Right);
        }

        [AvaloniaFact]
        public void FocusLine_AddPanelOpen_KeepsTheLineOfTheTreePanel()
        {
            var screen = Show();

            screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);

            Assert.True(screen.View.MenuAddPanel.IsOpen);
            AssertLineOn(screen.Left);
            AssertLineOff(screen.Right);

            screen.View.MenuAddPanel.Close();
            screen.Right.FindControl<ComboBox>("picker")!.Focus();
            Settle(screen.Window);

            AssertLineOff(screen.Left);
        }
    }
}
