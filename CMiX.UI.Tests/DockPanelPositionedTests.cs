using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The controls of the row take the corners in the order that they show on screen.
    public class DockPanelPositionedTests
    {
        private static Button Docked(Dock dock) 
        {
            var button = new Button();
            DockPanel.SetDock(button, dock);
            return button;
        }

        private static ControlPosition PositionOf(Control control) => PositionedControl.GetPosition(control);

        [AvaloniaFact]
        public void Position_OneChild_IsRoundedOnAllCorners()
        {
            var panel = new DockPanelPositioned();
            var only = new Button();
            panel.Children.Add(only);

            Assert.Equal(ControlPosition.All, PositionOf(only));
        }

        [AvaloniaFact]
        public void Position_PanelChangesToTheLeftOfARow_LastChildLosesTheRightSide()
        {
            var panel = new DockPanelPositioned();
            var first = Docked(Dock.Left);
            var last = new Button();
            panel.Children.Add(first);
            panel.Children.Add(last);

            PositionedControl.SetPosition(panel, ControlPosition.Left);

            Assert.Equal(ControlPosition.Left, PositionOf(first));
            Assert.Equal(ControlPosition.None, PositionOf(last));
        }

        [AvaloniaFact]
        public void Position_APanelAtTheLeftOfASpacedRow_KeepsTheRightSideOfItsLastChild()
        {
            var first = Docked(Dock.Left);
            var last = new Button();
            var inner = new DockPanelPositioned { Children = { first, last } };
            var icon = Docked(Dock.Right);
            var row = new DockPanelPositioned { HorizontalSpacing = 4, Children = { icon, inner } };
            TestWindow.Show(row);

            Assert.Equal(ControlPosition.Left, PositionOf(inner));
            Assert.Equal(ControlPosition.Left, PositionOf(first));
            Assert.Equal(ControlPosition.Right, PositionOf(last));
        }

        [AvaloniaFact]
        public void Position_APanelAtTheLeftOfAStitchedRow_LastChildLosesTheRightSide()
        {
            var first = Docked(Dock.Left);
            var last = new Button();
            var inner = new DockPanelPositioned { Children = { first, last } };
            DockPanel.SetDock(inner, Dock.Left);
            var row = new DockPanelPositioned { Children = { inner, new Button() } };
            TestWindow.Show(row);

            Assert.Equal(ControlPosition.Left, PositionOf(first));
            Assert.Equal(ControlPosition.None, PositionOf(last));
        }

        [AvaloniaFact]
        public void Position_LeftFillAndRight_AreLeftNoneRight()
        {
            var panel = new DockPanelPositioned();
            var left = Docked(Dock.Left);
            var right = Docked(Dock.Right);
            var fill = new Button();
            panel.Children.Add(right);
            panel.Children.Add(left);
            panel.Children.Add(fill);

            Assert.Equal(ControlPosition.Left, PositionOf(left));
            Assert.Equal(ControlPosition.None, PositionOf(fill));
            Assert.Equal(ControlPosition.Right, PositionOf(right));
        }

        [AvaloniaFact]
        public void Position_ARightChild_IsReadFromTheRightEdge()
        {
            var panel = new DockPanelPositioned();
            var outer = Docked(Dock.Right);
            var inner = Docked(Dock.Right);
            var fill = new Button();
            panel.Children.Add(outer);
            panel.Children.Add(inner);
            panel.Children.Add(fill);

            Assert.Equal(ControlPosition.Left, PositionOf(fill));
            Assert.Equal(ControlPosition.None, PositionOf(inner));
            Assert.Equal(ControlPosition.Right, PositionOf(outer));
        }

        [AvaloniaFact]
        public void Position_APopup_IsNotPartOfTheRow()
        {
            var panel = new DockPanelPositioned();
            var left = Docked(Dock.Left);
            var popup = new Popup();
            var fill = new Button();
            panel.Children.Add(left);
            panel.Children.Add(popup);
            panel.Children.Add(fill);

            Assert.Equal(ControlPosition.Left, PositionOf(left));
            Assert.Equal(ControlPosition.Right, PositionOf(fill));
        }

        [AvaloniaFact]
        public void Position_AfterARemovedChild_GivesTheNewEndTheCorner()
        {
            var panel = new DockPanelPositioned();
            var left = Docked(Dock.Left);
            var fill = new Button();
            var right = Docked(Dock.Right);
            panel.Children.Add(right);
            panel.Children.Add(left);
            panel.Children.Add(fill);

            panel.Children.Remove(right);

            Assert.Equal(ControlPosition.Right, PositionOf(fill));
        }

        [AvaloniaFact]
        public void Position_AHiddenChild_IsNotPartOfTheRow()
        {
            var panel = new DockPanelPositioned();
            var left = Docked(Dock.Left);
            var hidden = Docked(Dock.Right);
            hidden.IsVisible = false;
            panel.Children.Add(hidden);
            panel.Children.Add(left);

            Assert.Equal(ControlPosition.All, PositionOf(left));
        }

        [AvaloniaFact]
        public void Position_AChildThatShowsOrHides_GivesThePositionsAgain()
        {
            var panel = new DockPanelPositioned();
            var left = Docked(Dock.Left);
            var right = Docked(Dock.Right);
            panel.Children.Add(right);
            panel.Children.Add(left);

            right.IsVisible = false;
            Assert.Equal(ControlPosition.All, PositionOf(left));

            right.IsVisible = true;
            Assert.Equal(ControlPosition.Left, PositionOf(left));
            Assert.Equal(ControlPosition.Right, PositionOf(right));
        }
    }
}
