// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Threading;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Converters;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // BorderPositioned takes the corners and the edges of its place from ControlPositionRules and the live tokens.
    public class BorderPositionedTests
    {
        private static double Radius => Tokens.Get<CornerRadius>("CornerRadiusAll").TopLeft;

        private static double Line => Tokens.Get<Thickness>("OutlineThickness").Top;

        private static BorderPositioned Field() => new() { Height = 20 };

        private static DockPanelPositioned Row(BorderPositioned first, BorderPositioned last)
        {
            DockPanel.SetDock(first, Dock.Left);
            return new DockPanelPositioned { Children = { first, last } };
        }

        [AvaloniaTheory]
        [InlineData(ControlPosition.All)]
        [InlineData(ControlPosition.Top)]
        [InlineData(ControlPosition.Bottom)]
        [InlineData(ControlPosition.Left)]
        [InlineData(ControlPosition.Right)]
        [InlineData(ControlPosition.None)]
        public void Show_APlaceAlone_HasTheCornersAndEdgesOfThatPlace(ControlPosition position)
        {
            var border = Field();
            PositionedControl.SetPosition(border, position);
            TestWindow.Show(border);

            Assert.Equal(ControlPositionRules.CornersOf(position, false, ControlPosition.All, Radius, CornerSide.All), border.CornerRadius);
            Assert.Equal(ControlPositionRules.EdgesOf(position, false, ControlPosition.All, Line), border.BorderThickness);
        }

        [AvaloniaFact]
        public void Show_AStitchedColumn_HasTheOuterCornersAndOverlapsTheLines()
        {
            var top = Field();
            var middle = Field();
            var bottom = Field();
            var column = new StackPanelPositioned { Orientation = Orientation.Vertical, Children = { top, middle, bottom } };
            PositionedControl.SetStitched(column, true);
            TestWindow.Show(column);

            Assert.Equal(new CornerRadius(Radius, Radius, 0, 0), top.CornerRadius);
            Assert.Equal(new CornerRadius(0), middle.CornerRadius);
            Assert.Equal(new CornerRadius(0, 0, Radius, Radius), bottom.CornerRadius);
            Assert.Equal(new Thickness(Line), top.BorderThickness);
            Assert.Equal(new Thickness(Line), middle.BorderThickness);
            Assert.Equal(new Thickness(Line), bottom.BorderThickness);
            Assert.Equal(top.Bounds.Bottom - Line, middle.Bounds.Top);
        }

        [AvaloniaFact]
        public void Show_AStitchedRow_HasTheOuterCornersAndOverlapsTheLine()
        {
            var left = Field();
            var right = Field();
            var row = Row(left, right);
            PositionedControl.SetStitched(row, true);
            TestWindow.Show(row);

            Assert.Equal(new CornerRadius(Radius, 0, 0, Radius), left.CornerRadius);
            Assert.Equal(new CornerRadius(0, Radius, Radius, 0), right.CornerRadius);
            Assert.Equal(new Thickness(Line), left.BorderThickness);
            Assert.Equal(new Thickness(Line), right.BorderThickness);
            Assert.Equal(left.Bounds.Right - Line, right.Bounds.Left);
        }

        [AvaloniaFact]
        public void Show_RowsInAStitchedColumn_TakeThePlaceOfTheirRow()
        {
            var topLeft = Field();
            var topRight = Field();
            var bottomLeft = Field();
            var bottomRight = Field();
            var column = new StackPanelPositioned
            {
                Orientation = Orientation.Vertical,
                Children = { Row(topLeft, topRight), Row(bottomLeft, bottomRight) },
            };
            PositionedControl.SetStitched(column, true);
            TestWindow.Show(column);

            Assert.Equal(ControlPosition.Bottom, PositionedControl.GetColumnPosition(bottomRight));
            Assert.Equal(new CornerRadius(Radius, 0, 0, 0), topLeft.CornerRadius);
            Assert.Equal(new CornerRadius(0, 0, Radius, 0), bottomRight.CornerRadius);
            Assert.Equal(new Thickness(Line), topLeft.BorderThickness);
            Assert.Equal(new Thickness(Line), bottomRight.BorderThickness);
        }

        [AvaloniaFact]
        public void ChangePosition_AfterShow_UpdatesTheCornersAndKeepsTheWholeLine()
        {
            var border = Field();
            TestWindow.Show(border);

            PositionedControl.SetStitched(border, true);
            PositionedControl.SetPosition(border, ControlPosition.Right);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new CornerRadius(0, Radius, Radius, 0), border.CornerRadius);
            Assert.Equal(new Thickness(Line), border.BorderThickness);
        }

        [AvaloniaTheory]
        [InlineData(CornerSide.Start)]
        [InlineData(CornerSide.End)]
        public void Show_OneSide_KeepsOnlyTheCornersOfThatSide(CornerSide side)
        {
            var border = new BorderPositioned { Height = 20, Corners = side };
            TestWindow.Show(border);

            var expected = new CornerRadius(0, Radius, Radius, 0);
            if (side == CornerSide.Start)
                expected = new CornerRadius(Radius, 0, 0, Radius);
            Assert.Equal(expected, border.CornerRadius);
            Assert.Equal(new Thickness(Line), border.BorderThickness);
        }

        [AvaloniaTheory]
        [InlineData(ControlPosition.All, 1, 1)]
        [InlineData(ControlPosition.Top, 1, 1)]
        [InlineData(ControlPosition.Bottom, 0, 0)]
        [InlineData(ControlPosition.Left, 1, 0)]
        [InlineData(ControlPosition.Right, 0, 1)]
        public void Show_TopSide_KeepsOnlyTheTopCornersOfThePlace(ControlPosition position, double topLeftShare, double topRightShare)
        {
            var border = new BorderPositioned { Height = 20, Corners = CornerSide.Top };
            PositionedControl.SetPosition(border, position);
            TestWindow.Show(border);

            Assert.Equal(new CornerRadius(topLeftShare * Radius, topRightShare * Radius, 0, 0), border.CornerRadius);
            Assert.Equal(new Thickness(Line), border.BorderThickness);
        }

        [AvaloniaFact]
        public void ChangeCorners_AfterShow_UpdatesTheCorners()
        {
            var border = Field();
            TestWindow.Show(border);

            border.Corners = CornerSide.End;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new CornerRadius(0, Radius, Radius, 0), border.CornerRadius);

            border.Corners = CornerSide.All;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new CornerRadius(Radius), border.CornerRadius);
        }

        [AvaloniaFact]
        public void ChangeCornerRadiusAll_AtRunTime_UpdatesTheCorners()
        {
            var resources = Application.Current!.Resources;
            var hadOwnValue = resources.TryGetValue("CornerRadiusAll", out var ownValue);
            var border = Field();
            PositionedControl.SetPosition(border, ControlPosition.Left);
            TestWindow.Show(border);

            try
            {
                resources["CornerRadiusAll"] = new CornerRadius(7);
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(new CornerRadius(7, 0, 0, 7), border.CornerRadius);
            }
            finally
            {
                if (hadOwnValue)
                    resources["CornerRadiusAll"] = ownValue;
                else
                    resources.Remove("CornerRadiusAll");
            }
        }

        [AvaloniaFact]
        public void Show_ALocalBorderThickness_KeepsTheLocalValue()
        {
            var border = new BorderPositioned { Height = 20, BorderThickness = new Thickness(0) };
            TestWindow.Show(border);

            PositionedControl.SetPosition(border, ControlPosition.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new Thickness(0), border.BorderThickness);
            Assert.Equal(new CornerRadius(Radius, 0, 0, Radius), border.CornerRadius);
        }

        [AvaloniaFact]
        public void Show_ClipsContent_ClipsToTheSameCorners()
        {
            var border = new BorderPositioned { Height = 20, ClipsContent = true };
            PositionedControl.SetPosition(border, ControlPosition.Left);
            TestWindow.Show(border);

            Assert.True(border.ClipToBounds);
            Assert.Equal(border.CornerRadius, ClipRadius(border));
            Assert.Equal(new CornerRadius(Radius, 0, 0, Radius), ClipRadius(border));
        }

        [AvaloniaFact]
        public void Show_NoClipsContent_DoesNotClip()
        {
            var border = Field();
            TestWindow.Show(border);

            Assert.False(border.ClipToBounds);
        }

        // The renderer clips a visual with ClipToBounds to the radius of its round rect clip interface.
        private static CornerRadius ClipRadius(Border border)
        {
            var clip = typeof(Border).GetInterfaces().Single(type => type.Name == "IVisualWithRoundRectClip");
            return (CornerRadius)clip.GetProperty("ClipToBoundsRadius")!.GetValue(border)!;
        }
    }
}
