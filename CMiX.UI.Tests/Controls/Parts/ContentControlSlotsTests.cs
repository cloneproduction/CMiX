// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Parts
{
    using Parts = CMiX.UI.Tests.Support.Parts;

    // The slots of a value: a cell of ControlHeightMD that touches the field, no cell for an empty slot, and no clip of the content.
    public class ContentControlSlotsTests
    {
        private const double SlotWidth = 20;

        private static double CellWidth => Tokens.Get<double>("ControlHeightMD");

        private static ContentControlSlots Show(ContentControlSlots slots)
        {
            slots.Content ??= new Border();
            TestWindow.Show(slots, 400, 100);
            return slots;
        }

        private static ContentControlSlots SlotsOf(Visual root) => root.GetVisualDescendants().OfType<ContentControlSlots>().Single();

        private static Border ContentBorderOf(ContentControlSlots slots) => Parts.Find<Border>(slots, "borderContent");

        private static double LeftOf(ContentControlSlots slots) => ContentBorderOf(slots).TranslatePoint(new Point(0, 0), slots)!.Value.X;

        private static double RightOf(ContentControlSlots slots)
        {
            var border = ContentBorderOf(slots);
            return border.TranslatePoint(new Point(border.Bounds.Width, 0), slots)!.Value.X;
        }

        [AvaloniaFact]
        public void Show_ATrailingContent_EndsTheContentAtTheCellWithNoGap()
        {
            var slots = Show(new ContentControlSlots { TrailingContent = new Border { Width = SlotWidth } });

            Assert.Equal(slots.Bounds.Width - CellWidth, RightOf(slots), 3);
        }

        [AvaloniaFact]
        public void Show_NoTrailingContent_TheContentReachesTheRightEdge()
        {
            var slots = Show(new ContentControlSlots());

            Assert.Equal(slots.Bounds.Width, RightOf(slots), 3);
        }

        [AvaloniaFact]
        public void Show_NoTrailingContentUnderAPanelThatReservesTrailing_EndsTheContentAtTheCell()
        {
            var slots = new ContentControlSlots { Content = new Border() };
            var panel = new StackPanel { Children = { slots } };
            ContentControlSlots.SetReservesTrailing(panel, true);
            TestWindow.Show(panel, 400, 100);

            Assert.Equal(slots.Bounds.Width - CellWidth, RightOf(slots), 3);
        }

        [AvaloniaFact]
        public void Show_ALeadingContent_StartsTheContentAtTheCellWithNoGap()
        {
            var slots = Show(new ContentControlSlots { LeadingContent = new Border { Width = SlotWidth } });

            Assert.Equal(CellWidth, LeftOf(slots), 3);
        }

        [AvaloniaFact]
        public void Show_ALeadingCheckBox_IsCenteredInACellOfControlHeightMD()
        {
            var toggle = new ToggleButton { Theme = Tokens.Theme("ToggleButtonBox") };
            var drag = new DragValue { Width = 200, LeadingContent = toggle };
            TestWindow.Show(drag, 300, 100);
            var cell = Parts.Find<Panel>(drag, "cellLeading");
            var center = toggle.TranslatePoint(new Point(toggle.Bounds.Width / 2, toggle.Bounds.Height / 2), cell)!.Value;

            Assert.Equal(CellWidth, cell.Bounds.Width, 3);
            Assert.Equal(cell.Bounds.Width / 2, center.X, 3);
            Assert.Equal(cell.Bounds.Height / 2, center.Y, 3);
            Assert.Equal(CellWidth, LeftOf(SlotsOf(drag)), 3);
        }

        [AvaloniaFact]
        public void Show_AFlatTrailingButton_TouchesTheFieldAndTheFieldKeepsItsOutline()
        {
            var button = new Button { Width = CellWidth, Theme = Tokens.Theme("ButtonRoundedRightNoHover") };
            var drag = new DragValue { Width = 200, TrailingContent = button };
            TestWindow.Show(drag, 300, 100);
            var slots = SlotsOf(drag);
            var buttonLeft = button.TranslatePoint(new Point(0, 0), slots)!.Value.X;

            Assert.Equal(0, buttonLeft - RightOf(slots), 3);
            Assert.Equal(Tokens.Get<Thickness>("OutlineThickness"), Parts.Find<Border>(drag, "borderValueDisplay").BorderThickness);
            Assert.Null(ContentBorderOf(slots).Clip);
        }

        [AvaloniaFact]
        public void Show_NoLeadingContent_TheContentStartsAtTheLeftEdge()
        {
            var slots = Show(new ContentControlSlots());

            Assert.Equal(0, LeftOf(slots), 3);
        }

        // The content draws its own corners, so the slots clip nothing.
        [AvaloniaTheory]
        [InlineData(ControlPosition.Top)]
        [InlineData(ControlPosition.Middle)]
        [InlineData(ControlPosition.Bottom)]
        [InlineData(ControlPosition.All)]
        public void Position_EachStackPosition_LeavesTheContentUnclipped(ControlPosition position)
        {
            var slots = new ContentControlSlots();
            PositionedControl.SetPosition(slots, position);
            Show(slots);

            Assert.Null(ContentBorderOf(slots).Clip);
        }

        [AvaloniaFact]
        public void Show_AControlInTheTrailingContent_GetsTheDataContextAndTheLogicalParentOfTheSlots()
        {
            var dataContext = new object();
            var trailing = new Button();
            var slots = Show(new ContentControlSlots { DataContext = dataContext, TrailingContent = trailing });

            Assert.Same(dataContext, trailing.DataContext);
            Assert.Same(slots, trailing.GetLogicalParent());
        }
    }
}
