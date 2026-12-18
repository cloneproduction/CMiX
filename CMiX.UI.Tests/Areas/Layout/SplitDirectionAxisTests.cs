// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using CMiX.UI.Areas.Layout;
using CMiX.UI.Areas.Tree;
using Xunit;

namespace CMiX.UI.Tests.Areas.Layout
{
    public class SplitDirectionAxisTests
    {
        private static readonly Rect Rect = new(1, 2, 30, 40);
        private static readonly Point Point = new(5, 7);

        [Fact]
        public void Of_EachDirection_GivesOneSharedAxis()
        {
            Assert.Same(SplitDirectionAxis.Of(SplitDirection.Horizontal), SplitDirectionAxis.Of(SplitDirection.Horizontal));
            Assert.Same(SplitDirectionAxis.Of(SplitDirection.Vertical), SplitDirectionAxis.Of(SplitDirection.Vertical));
            Assert.NotSame(SplitDirectionAxis.Of(SplitDirection.Horizontal), SplitDirectionAxis.Of(SplitDirection.Vertical));
        }

        [Fact]
        public void Turn_Horizontal_KeepsTheRectAndThePoint()
        {
            var axis = SplitDirectionAxis.Of(SplitDirection.Horizontal);

            Assert.Equal(Rect, axis.Turn(Rect));
            Assert.Equal(Point, axis.Turn(Point));
        }

        [Fact]
        public void Turn_Vertical_ExchangesXAndYAndGivesTheFirstValueOnASecondTurn()
        {
            var axis = SplitDirectionAxis.Of(SplitDirection.Vertical);

            Assert.Equal(new Rect(2, 1, 40, 30), axis.Turn(Rect));
            Assert.Equal(new Point(7, 5), axis.Turn(Point));
            Assert.Equal(Rect, axis.Turn(axis.Turn(Rect)));
            Assert.Equal(Point, axis.Turn(axis.Turn(Point)));
        }

        [Fact]
        public void LeastHeight_EachDirection_TakesTheHigherSideBySideAndSumsStacked()
        {
            Assert.Equal(50, SplitDirectionAxis.Of(SplitDirection.Horizontal).LeastHeight(30, 8, 50));
            Assert.Equal(88, SplitDirectionAxis.Of(SplitDirection.Vertical).LeastHeight(30, 8, 50));
        }

        [Fact]
        public void LeastLength_EachDirection_IsZeroSideBySideAndTheLeastHeightStacked()
        {
            Assert.Equal(0, SplitDirectionAxis.Of(SplitDirection.Horizontal).LeastLength(() => 50));
            Assert.Equal(50, SplitDirectionAxis.Of(SplitDirection.Vertical).LeastLength(() => 50));
        }

        [Fact]
        public void LeastLength_Horizontal_DoesNotCallTheLeastHeight()
        {
            var calls = 0;

            SplitDirectionAxis.Of(SplitDirection.Horizontal).LeastLength(() =>
            {
                calls++;
                return 50;
            });

            Assert.Equal(0, calls);
        }

        [Fact]
        public void ResizeDirection_EachDirection_ResizesColumnsSideBySideAndRowsStacked()
        {
            Assert.Equal(GridResizeDirection.Columns, SplitDirectionAxis.Of(SplitDirection.Horizontal).ResizeDirection);
            Assert.Equal(GridResizeDirection.Rows, SplitDirectionAxis.Of(SplitDirection.Vertical).ResizeDirection);
        }

        [Fact]
        public void Cursor_EachDirection_IsWestEastSideBySideAndNorthSouthStacked()
        {
            Assert.Equal(StandardCursorType.SizeWestEast, SplitDirectionAxis.Of(SplitDirection.Horizontal).Cursor);
            Assert.Equal(StandardCursorType.SizeNorthSouth, SplitDirectionAxis.Of(SplitDirection.Vertical).Cursor);
        }

        [Fact]
        public void JoinWords_EachDirection_NameTheGrowthOfTheFirstAndTheSecondArea()
        {
            var horizontal = SplitDirectionAxis.Of(SplitDirection.Horizontal);
            var vertical = SplitDirectionAxis.Of(SplitDirection.Vertical);

            Assert.Equal("Right", horizontal.JoinFirstWord);
            Assert.Equal("Left", horizontal.JoinSecondWord);
            Assert.Equal("Down", vertical.JoinFirstWord);
            Assert.Equal("Up", vertical.JoinSecondWord);
        }
    }
}
