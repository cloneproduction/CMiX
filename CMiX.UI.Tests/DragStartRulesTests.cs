// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.UI.Controls.Parts;
using Xunit;

namespace CMiX.UI.Tests
{
    public class DragStartRulesTests
    {
        [Fact]
        public void IsDrag_MoveUnderDistance_IsNoDrag()
        {
            Assert.False(DragStartRules.IsDrag(new Point(10, 10), new Point(10 + DragStartRules.Distance - 0.5, 10)));
        }

        [Fact]
        public void IsDrag_MoveOfDistance_IsADrag()
        {
            Assert.True(DragStartRules.IsDrag(new Point(10, 10), new Point(10, 10 + DragStartRules.Distance)));
        }

        [Fact]
        public void IsDrag_DiagonalMove_UsesTheEuclideanLength()
        {
            Assert.False(DragStartRules.IsDrag(new Point(0, 0), new Point(2.5, 2.5)));
            Assert.True(DragStartRules.IsDrag(new Point(0, 0), new Point(3, 3)));
        }
    }
}
