// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Input;
using CMiX.UI.Areas;
using CMiX.UI.Areas.Tree;
using Xunit;

namespace CMiX.UI.Tests.Support
{
    // Three areas in a window: the Tree on the left, the Inspector above the Tabs on the right.
    internal sealed class AreaScreen : IDisposable
    {
        public const double InnerRatio = 0.6;

        public AreaScreen(double treeRatio)
        {
            Areas = new AreaTree(new AreaSplit(SplitDirection.Horizontal, treeRatio, Tree,
                new AreaSplit(SplitDirection.Vertical, InnerRatio, Inspector, Tabs)));
        }

        public AreaLeaf Tree { get; } = new("Tree");

        public AreaLeaf Inspector { get; } = new("Inspector");

        public AreaLeaf Tabs { get; } = new("Tabs");

        public AreaTree Areas { get; }

        public PanelAreas Panel { get; } = new();

        public Window Window { get; private set; } = null!;

        public AreaSplit Root => (AreaSplit)Areas.Root;

        public AreaSplit Inner => (AreaSplit)Root.Second;

        // Shows the tree in a window and renders one frame for the hit test.
        public void Show(double width, double height)
        {
            Panel.Tree = Areas;
            Window = TestWindow.Show(Panel, width, height);
            TestWindow.Render();
        }

        public Border HostOf(AreaLeaf leaf) => Assert.IsType<Border>(Panel.HostOf(leaf));

        public GridSplitterEdge EdgeOf(AreaSplit split) => Assert.IsType<GridSplitterEdge>(Panel.EdgeOf(split));

        public void MoveOver(AreaLeaf leaf) => PointerInput.Move(Window, PointerInput.CenterOf(Window, HostOf(leaf)));

        public void RightClick(Control control) => PointerInput.Click(Window, PointerInput.CenterOf(Window, control), MouseButton.Right);

        public void Dispose() => Window?.Close();
    }
}
