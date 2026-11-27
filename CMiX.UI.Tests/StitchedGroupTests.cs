// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Vector;
using CMiX.UI.Converters;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // A group that is one value (a vector, a range) has no gap and one shared line: each field keeps its trailing edge,
    // the first keeps its leading edge too. Separate values on a card keep SpacingItem and a full outline each.
    public class StitchedGroupTests
    {
        private static double Line => Tokens.Get<Thickness>("OutlineThickness").Top;

        private static List<Border> ValueBorders(Control root) =>
            root.GetVisualDescendants().OfType<Border>().Where(border => border.Name == "borderValueDisplay").ToList();

        [AvaloniaFact]
        public void Show_AVector_SharesOneLineBetweenItsFields()
        {
            var vector = new Vector2 { Width = 200 };
            TestWindow.Show(vector, 300, 100);
            Dispatcher.UIThread.RunJobs();

            var panel = vector.GetVisualDescendants().OfType<StackPanelPositioned>().Single();
            var borders = ValueBorders(vector);

            Assert.Equal(Tokens.Get<double>("SpacingStitched"), panel.Spacing);
            Assert.Equal(0, panel.Spacing);
            Assert.Equal(new Thickness(Line), borders[0].BorderThickness);
            Assert.Equal(new Thickness(Line, 0, Line, Line), borders[1].BorderThickness);
        }

        [AvaloniaFact]
        public void Show_TwoValuesOnACard_KeepSpacingItem()
        {
            var card = new StackPanel
            {
                Spacing = Tokens.SpacingItem,
                Children = { new DragValue { Width = 200 }, new DragValue { Width = 200 } },
            };
            TestWindow.Show(card, 300, 100);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Tokens.Get<double>("SpacingItem"), card.Spacing);
            Assert.All(ValueBorders(card), border => Assert.Equal(new Thickness(Line), border.BorderThickness));
        }

        [AvaloniaFact]
        public void Show_AStackOfSeparateValues_KeepsTheFullOutline()
        {
            var stack = new StackPanelPositioned { Children = { new DragValue { Width = 200 }, new DragValue { Width = 200 } } };
            TestWindow.Show(stack, 300, 100);
            Dispatcher.UIThread.RunJobs();

            var borders = ValueBorders(stack);

            Assert.Equal(Tokens.Get<double>("SpacingItem"), stack.Spacing);
            Assert.Equal(new Thickness(Line), borders[0].BorderThickness);
            Assert.Equal(new Thickness(Line), borders[1].BorderThickness);
        }

        private static Thickness Convert(ControlPosition position, bool stitched)
        {
            var converter = new ControlPositionToBorderThicknessConverter();
            var values = new List<object?> { position, stitched };
            return Assert.IsType<Thickness>(converter.Convert(values, typeof(Thickness), null, CultureInfo.InvariantCulture));
        }

        [AvaloniaTheory]
        [InlineData(ControlPosition.Left, 1, 1, 1, 1)]
        [InlineData(ControlPosition.None, 0, 1, 1, 1)]
        [InlineData(ControlPosition.Right, 0, 1, 1, 1)]
        [InlineData(ControlPosition.Top, 1, 1, 1, 1)]
        [InlineData(ControlPosition.Middle, 1, 0, 1, 1)]
        [InlineData(ControlPosition.Bottom, 1, 0, 1, 1)]
        [InlineData(ControlPosition.All, 1, 1, 1, 1)]
        public void Convert_AStitchedPosition_KeepsItsTrailingEdgeAndTheFirstItsLeadingEdge(ControlPosition position, int left, int top, int right, int bottom)
        {
            Assert.Equal(new Thickness(left * Line, top * Line, right * Line, bottom * Line), Convert(position, stitched: true));
        }

        [AvaloniaTheory]
        [InlineData(ControlPosition.Left)]
        [InlineData(ControlPosition.None)]
        [InlineData(ControlPosition.Right)]
        [InlineData(ControlPosition.Top)]
        [InlineData(ControlPosition.Middle)]
        [InlineData(ControlPosition.Bottom)]
        [InlineData(ControlPosition.All)]
        public void Convert_APositionOutsideAStitchedGroup_KeepsTheFullOutline(ControlPosition position)
        {
            Assert.Equal(new Thickness(Line), Convert(position, stitched: false));
        }
    }
}
