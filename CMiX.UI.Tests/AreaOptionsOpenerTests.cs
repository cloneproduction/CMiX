// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Areas;
using CMiX.UI.Menus;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // A right click on a control with OnContextRequest opens the Area menu of the area that holds the control.
    public class AreaOptionsOpenerTests
    {
        private const double HalfRatio = 0.5;

        private sealed class TwoAreas
        {
            public AreaLeaf Tree { get; } = new("Tree");
            public AreaLeaf Inspector { get; } = new("Inspector");
            public AreaTree Areas { get; }
            public PanelAreas Panel { get; } = new();
            public Window Window { get; set; } = null!;

            public TwoAreas()
            {
                Areas = new AreaTree(new AreaSplit(SplitDirection.Horizontal, HalfRatio, Tree, Inspector));
            }
        }

        private static TwoAreas Show()
        {
            var least = Tokens.Get<double>(PanelAreas.AreaMinSizeKey);
            var areas = new TwoAreas();
            areas.Panel.LeafTemplate = new FuncDataTemplate<AreaLeaf>((leaf, _) =>
            {
                var header = new Border { Background = Brushes.Transparent };
                AreaOptionsOpener.SetOnContextRequest(header, true);
                return header;
            });
            areas.Panel.Tree = areas.Areas;
            areas.Window = TestWindow.Show(areas.Panel, least * 6, least * 4);
            TestWindow.Render();
            return areas;
        }

        private static Border HeaderOf(TwoAreas areas, AreaLeaf leaf) => Assert.IsType<Border>(areas.Panel.HostOf(leaf)!.Child);

        private static void RightClick(TwoAreas areas, Control control)
        {
            var center = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), areas.Window)!.Value;
            areas.Window.MouseMove(center);
            Dispatcher.UIThread.RunJobs();
            areas.Window.MouseDown(center, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();
            areas.Window.MouseUp(center, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void RightClick_OnAControlWithTheProperty_OpensTheAreaMenuOfItsArea()
        {
            var areas = Show();
            var header = HeaderOf(areas, areas.Inspector);

            RightClick(areas, header);

            var menu = Assert.IsType<ContextMenu>(header.ContextMenu);
            Assert.True(menu.IsOpen);
            menu.ItemsSource!.OfType<MenuItem>().Single(row => MenuAnchor.GetId(row) == AreaOptionsMenu.CloseId)
                .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.Same(areas.Tree, areas.Areas.Root);
        }

        [AvaloniaFact]
        public void RightClick_AfterThePropertyTurnsOff_OpensNoMenu()
        {
            var areas = Show();
            var header = HeaderOf(areas, areas.Inspector);
            AreaOptionsOpener.SetOnContextRequest(header, false);

            RightClick(areas, header);

            Assert.Null(header.ContextMenu);
        }
    }
}
