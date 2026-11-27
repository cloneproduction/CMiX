// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The slots of a value: the gap before a slot, no gap for an empty slot, and the corners of the stack position.
    public class ContentControlSlotsTests
    {
        private const double SlotWidth = 20;

        private static double SpacingSM => Tokens.Get<double>("SpacingSM");

        private static ContentControlSlots Show(ContentControlSlots slots)
        {
            slots.Content ??= new Border();
            TestWindow.Show(slots, 400, 100);
            return slots;
        }

        private static Border ContentBorderOf(ContentControlSlots slots) => Parts.Find<Border>(slots, "borderContent");

        private static double LeftOf(ContentControlSlots slots) => ContentBorderOf(slots).TranslatePoint(new Point(0, 0), slots)!.Value.X;

        private static double RightOf(ContentControlSlots slots)
        {
            var border = ContentBorderOf(slots);
            return border.TranslatePoint(new Point(border.Bounds.Width, 0), slots)!.Value.X;
        }

        [AvaloniaFact]
        public void Show_ATrailingContent_EndsTheContentSpacingBeforeTheSlot()
        {
            var slots = Show(new ContentControlSlots { TrailingContent = new Border { Width = SlotWidth } });

            Assert.Equal(slots.Bounds.Width - SlotWidth - SpacingSM, RightOf(slots), 3);
        }

        [AvaloniaFact]
        public void Show_NoTrailingContent_TheContentReachesTheRightEdge()
        {
            var slots = Show(new ContentControlSlots());

            Assert.Equal(slots.Bounds.Width, RightOf(slots), 3);
        }

        [AvaloniaFact]
        public void Show_ALeadingContent_StartsTheContentSpacingAfterTheSlot()
        {
            var slots = Show(new ContentControlSlots { LeadingContent = new Border { Width = SlotWidth } });

            Assert.Equal(SlotWidth + SpacingSM, LeftOf(slots), 3);
        }

        [AvaloniaFact]
        public void Show_NoLeadingContent_TheContentStartsAtTheLeftEdge()
        {
            var slots = Show(new ContentControlSlots());

            Assert.Equal(0, LeftOf(slots), 3);
        }

        [AvaloniaTheory]
        [InlineData(ControlPosition.Top, "CornerRadiusTop")]
        [InlineData(ControlPosition.Middle, "CornerRadiusNone")]
        [InlineData(ControlPosition.Bottom, "CornerRadiusBottom")]
        [InlineData(ControlPosition.All, "CornerRadiusAll")]
        public void Position_EachStackPosition_GivesTheBorderTheCornersOfThatPosition(ControlPosition position, string cornerKey)
        {
            var slots = new ContentControlSlots();
            PositionedControl.SetPosition(slots, position);
            Show(slots);

            Assert.Equal(Tokens.Get<CornerRadius>(cornerKey), RoundedClip.GetCornerRadius(ContentBorderOf(slots)));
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
