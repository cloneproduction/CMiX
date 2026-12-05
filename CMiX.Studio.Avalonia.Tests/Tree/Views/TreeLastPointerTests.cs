// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Platform;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Popups;
using CMiX.UI.Popups.Placement;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Tree.Views
{
    // The last pointer of the tree is the pointer of now only while the pointer is over the tree.
    public class TreeLastPointerTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose()
        {
            windows.Dispose();
            Dispatcher.UIThread.RunJobs();
        }

        private TreeMainScreen ShowWithThePointerOverTheTree()
        {
            var screen = TreeMainScreen.Show(windows, panel: PanelChoice.Tree);
            screen.Window.Settle();
            screen.Window.Hover(screen.Window.CenterOf(screen.View.Scroller));
            return screen;
        }

        private static TreeLastPointer PointerOf(TreeMainScreen screen) => screen.View.Context.Part<TreeLastPointer>();

        // A point of the window on the right of the tree, else under it.
        private static Point OutsideOf(TreeMainScreen screen)
        {
            var tree = PopupAnchoring.RectOf(screen.View);
            var window = screen.Window.Bounds;
            if (tree.Right + 20 < window.Width)
                return new Point(tree.Right + 10, tree.Center.Y);

            return new Point(tree.Center.X, tree.Bottom + 10);
        }

        [AvaloniaFact]
        public void IsOverTree_AfterAMoveOverTheTree_IsTrue()
        {
            var screen = ShowWithThePointerOverTheTree();

            Assert.True(PointerOf(screen).IsOverTree);
        }

        [AvaloniaFact]
        public void IsOverTree_AfterThePointerLeavesTheTree_IsFalse()
        {
            var screen = ShowWithThePointerOverTheTree();

            screen.Window.Hover(OutsideOf(screen));

            Assert.False(PointerOf(screen).IsOverTree);
        }

        [AvaloniaFact]
        public void IsOverTree_AfterTheWindowDeactivates_IsFalse()
        {
            var screen = ShowWithThePointerOverTheTree();

            // What Windows calls when the user clicks in another application. The callback is internal to Avalonia.
            var deactivated = (Action)typeof(IWindowBaseImpl).GetProperty("Deactivated")!.GetValue(screen.Window.PlatformImpl)!;
            deactivated();
            Dispatcher.UIThread.RunJobs();

            Assert.False(PointerOf(screen).IsOverTree);
        }
    }
}
