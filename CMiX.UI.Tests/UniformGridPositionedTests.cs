// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.VisualTree;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // A row of UniformGridPositioned fills its width to the pixel, so no parent crops the corners of the last child.
    public class UniformGridPositionedTests
    {
        private static UniformGridPositioned Row(double width, int count)
        {
            var row = new UniformGridPositioned
            {
                Rows = 1,
                ColumnSpacing = 1,
                Width = width,
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            for (int i = 0; i < count; i++)
                row.Children.Add(new Border());
            TestWindow.Show(row, 600, 100);
            return row;
        }

        [AvaloniaTheory]
        [InlineData(300, 9)]
        [InlineData(182.4, 9)]
        [InlineData(156, 9)]
        [InlineData(250, 3)]
        public void Arrange_OneRow_EndsAtTheRightEdge(double width, int count)
        {
            var row = Row(width, count);
            var last = row.Children[^1];

            Assert.Equal(0, row.Children[0].Bounds.Left);
            Assert.Equal(row.Bounds.Width, last.Bounds.Right);
        }

        [AvaloniaFact]
        public void Arrange_OneRow_KeepsTheSpacingBetweenTheChildren()
        {
            var row = Row(182.4, 9);

            for (int i = 1; i < row.Children.Count; i++)
                Assert.Equal(1, row.Children[i].Bounds.Left - row.Children[i - 1].Bounds.Right);
        }

        [AvaloniaFact]
        public void Position_OneRow_IsLeftNoneRight()
        {
            var row = Row(300, 3);

            Assert.Equal(ControlPosition.Left, PositionedControl.GetPosition(row.Children[0]));
            Assert.Equal(ControlPosition.None, PositionedControl.GetPosition(row.Children[1]));
            Assert.Equal(ControlPosition.Right, PositionedControl.GetPosition(row.Children[2]));
        }

        [AvaloniaFact]
        public void Show_TheModesOfColorPickerSliders_FillTheRowWithJoinedCorners()
        {
            var picker = new ColorPickerSliders { Width = 183, HorizontalAlignment = HorizontalAlignment.Left };
            TestWindow.Show(picker, 400, 800);
            var radios = picker.GetVisualDescendants().OfType<RadioButton>().ToArray();
            var row = (Control)radios[0].GetVisualParent()!;

            Assert.Equal(ControlPosition.Left, PositionedControl.GetPosition(radios[0]));
            Assert.Equal(ControlPosition.Right, PositionedControl.GetPosition(radios[2]));
            Assert.Equal(row.Bounds.Width, radios[2].Bounds.Right);
        }

        [AvaloniaFact]
        public void Show_ToggleButtonPopup_HasAllCornersRounded()
        {
            var toggle = new ToggleButton { Theme = Tokens.Theme("ToggleButtonPopup"), Content = "Add", Width = 200 };
            TestWindow.Show(toggle);
            var border = toggle.GetVisualDescendants().OfType<Border>().First(b => b.Name == "border");

            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), border.CornerRadius);
        }
    }
}
