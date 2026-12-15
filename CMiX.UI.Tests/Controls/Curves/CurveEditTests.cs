// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using CMiX.UI.Controls.Curves;
using Xunit;

namespace CMiX.UI.Tests.Controls.Curves
{
    public class CurveEditTests
    {
        private const float Tolerance = 1e-5f;

        private static CurvePoint Smooth(float x, float y) => new(x, y, CurvePointShape.Smooth, 0f);

        private static float[] Xs(CurveEdit curve) => curve.Points.Select(p => p.X).ToArray();

        private static CurveEdit ThreePoints()
        {
            var curve = CurveEdit.Identity();
            curve.Load(new[] { Smooth(0f, 0f), Smooth(0.5f, 0.5f), Smooth(1f, 1f) });
            return curve;
        }

        [Fact]
        public void Add_APlace_KeepsTheOrderAndSelectsOnlyTheNewPoint()
        {
            var curve = CurveEdit.Identity();

            var index = curve.Add(0.25f, 0.75f);

            Assert.Equal(1, index);
            Assert.Equal(new[] { 0f, 0.25f, 1f }, Xs(curve));
            Assert.Equal(0.75f, curve.Points[1].Y);
            Assert.Equal(new[] { 1 }, curve.Selection);
        }

        [Fact]
        public void Add_AtAnEndOrWithinTheGap_ReturnsMinusOneAndChangesNothing()
        {
            var curve = ThreePoints();

            Assert.Equal(-1, curve.Add(0f, 0.5f));
            Assert.Equal(-1, curve.Add(1f, 0.5f));
            Assert.Equal(-1, curve.Add(0.5f + CurveEdit.MinimumGap / 2f, 0.5f));
            Assert.Equal(-1, curve.Add(CurveEdit.MinimumGap / 2f, 0.5f));
            Assert.Equal(new[] { 0f, 0.5f, 1f }, Xs(curve));
        }

        [Fact]
        public void AddSnapped_OffTheGrid_PutsXAndYOnTheGrid()
        {
            var curve = CurveEdit.Identity();
            curve.GridColumns = 4;
            curve.GridRows = 4;

            Assert.Equal(1, curve.AddSnapped(0.3f, 0.6f));

            Assert.Equal(0.25f, curve.Points[1].X);
            Assert.Equal(0.5f, curve.Points[1].Y);
        }

        [Fact]
        public void Add_OffTheGrid_KeepsXAndY()
        {
            var curve = CurveEdit.Identity();
            curve.GridColumns = 4;
            curve.GridRows = 4;

            curve.Add(0.3f, 0.6f);

            Assert.Equal(0.3f, curve.Points[1].X);
            Assert.Equal(0.6f, curve.Points[1].Y);
        }

        [Fact]
        public void MoveSelectionBy_TheEnds_KeepXZeroAndOne()
        {
            var curve = ThreePoints();
            curve.Select(0);
            curve.SelectAlso(2);

            curve.BeginMove();
            curve.MoveSelectionBy(0.3f, -0.2f);
            curve.EndMove();

            Assert.Equal(new[] { 0f, 0.5f, 1f }, Xs(curve));
            Assert.Equal(0f, curve.Points[0].Y);
            Assert.Equal(0.8f, curve.Points[2].Y, Tolerance);
        }

        [Fact]
        public void MoveSelectionBy_PastTheNeighbor_StopsTheGapBeforeIt()
        {
            var curve = ThreePoints();
            curve.Select(1);

            curve.BeginMove();
            curve.MoveSelectionBy(0.9f, 0.9f);

            Assert.Equal(1f - CurveEdit.MinimumGap, curve.Points[1].X, Tolerance);
            Assert.Equal(1f, curve.Points[1].Y);

            curve.MoveSelectionBy(-0.9f, -0.9f);

            Assert.Equal(CurveEdit.MinimumGap, curve.Points[1].X, Tolerance);
            Assert.Equal(0f, curve.Points[1].Y);
        }

        [Fact]
        public void MoveSelectionBy_TwoSelectedPointsToTheRight_KeepTheirOrder()
        {
            var curve = CurveEdit.Identity();
            curve.Load(new[] { Smooth(0f, 0f), Smooth(0.2f, 0.2f), Smooth(0.4f, 0.4f), Smooth(1f, 1f) });
            curve.Select(1);
            curve.SelectAlso(2);

            curve.BeginMove();
            curve.MoveSelectionBy(0.3f, 0f);

            Assert.Equal(new[] { 0f, 0.5f, 0.7f, 1f }, Xs(curve), new FloatComparer());
        }

        [Fact]
        public void MoveSelectionBy_OffTheGrid_MovesFree()
        {
            var curve = ThreePoints();
            curve.GridColumns = 8;
            curve.GridRows = 8;
            curve.Select(1);

            curve.BeginMove();
            curve.MoveSelectionBy(0.07f, 0.07f);

            Assert.Equal(0.57f, curve.Points[1].X, Tolerance);
            Assert.Equal(0.57f, curve.Points[1].Y, Tolerance);
        }

        [Fact]
        public void MoveSelectionSnappedBy_OffTheGrid_RoundsToTheGrid()
        {
            var curve = ThreePoints();
            curve.GridColumns = 8;
            curve.GridRows = 8;
            curve.Select(1);

            curve.BeginMove();
            curve.MoveSelectionSnappedBy(0.07f, 0.07f);

            Assert.Equal(0.625f, curve.Points[1].X);
            Assert.Equal(0.625f, curve.Points[1].Y);
        }

        [Fact]
        public void Nudge_TheSelection_MovesItByTheStepWithinTheLimits()
        {
            var curve = ThreePoints();
            curve.Select(1);

            curve.Nudge(0.1f, 0.6f);

            Assert.Equal(0.6f, curve.Points[1].X, Tolerance);
            Assert.Equal(1f, curve.Points[1].Y);
        }

        [Fact]
        public void RemoveSelection_EveryPoint_KeepsTheEnds()
        {
            var curve = ThreePoints();
            curve.Select(0);
            curve.SelectAlso(1);
            curve.SelectAlso(2);

            curve.RemoveSelection();

            Assert.Equal(new[] { 0f, 1f }, Xs(curve));
            Assert.Empty(curve.Selection);
        }

        [Fact]
        public void ActiveIndex_AfterSelectAndSelectAlso_IsThePointSelectedLast()
        {
            var curve = ThreePoints();
            Assert.Equal(-1, curve.ActiveIndex);

            curve.Select(2);
            Assert.Equal(2, curve.ActiveIndex);

            curve.SelectAlso(1);
            Assert.Equal(1, curve.ActiveIndex);

            curve.SelectAlso(1);
            Assert.Equal(2, curve.ActiveIndex);

            curve.ClearSelection();
            Assert.Equal(-1, curve.ActiveIndex);
        }

        [Fact]
        public void ActiveIndex_AfterAdd_IsTheNewPoint()
        {
            var curve = ThreePoints();

            var index = curve.Add(0.25f, 0.5f);

            Assert.Equal(index, curve.ActiveIndex);
        }

        [Fact]
        public void RemoveSelection_OfTheActivePoint_ClearsTheActivePoint()
        {
            var curve = ThreePoints();
            curve.Select(1);

            curve.RemoveSelection();

            Assert.Equal(-1, curve.ActiveIndex);
        }

        [Fact]
        public void CanRemoveSelection_OnlyEndsOrNothing_IsFalse()
        {
            var curve = ThreePoints();
            Assert.False(curve.CanRemoveSelection);

            curve.Select(0);
            curve.SelectAlso(2);
            Assert.False(curve.CanRemoveSelection);

            curve.SelectAlso(1);
            Assert.True(curve.CanRemoveSelection);
        }

        [Fact]
        public void MoveActiveTo_APlace_MovesOnlyTheActivePoint()
        {
            var curve = CurveEdit.Identity();
            curve.Load(new[] { Smooth(0f, 0f), Smooth(0.25f, 0.25f), Smooth(0.5f, 0.5f), Smooth(1f, 1f) });
            curve.Select(1);
            curve.SelectAlso(2);

            curve.MoveActiveTo(0.6f, 0.2f);

            Assert.Equal(new[] { 0f, 0.25f, 0.6f, 1f }, Xs(curve));
            Assert.Equal(0.2f, curve.Points[2].Y);
            Assert.Equal(0.25f, curve.Points[1].Y);
        }

        [Fact]
        public void MoveActiveTo_PastANeighbor_StopsTheGapBeforeIt()
        {
            var curve = ThreePoints();
            curve.Select(1);

            curve.MoveActiveTo(2f, 5f);

            Assert.Equal(1f - CurveEdit.MinimumGap, curve.Points[1].X, Tolerance);
            Assert.Equal(1f, curve.Points[1].Y);

            curve.MoveActiveTo(-1f, -1f);

            Assert.Equal(CurveEdit.MinimumGap, curve.Points[1].X, Tolerance);
            Assert.Equal(0f, curve.Points[1].Y);
        }

        [Fact]
        public void MoveActiveTo_AnEnd_KeepsItsX()
        {
            var curve = ThreePoints();
            curve.Select(2);

            curve.MoveActiveTo(0.5f, 0.4f);

            Assert.Equal(1f, curve.Points[2].X);
            Assert.Equal(0.4f, curve.Points[2].Y);
        }

        [Fact]
        public void MoveActiveTo_WithNoActivePoint_ChangesNothing()
        {
            var curve = ThreePoints();
            var changes = 0;
            curve.Changed += (_, _) => changes++;

            curve.MoveActiveTo(0.3f, 0.3f);

            Assert.Equal(new[] { 0f, 0.5f, 1f }, Xs(curve));
            Assert.Equal(0, changes);
        }

        [Fact]
        public void SelectAlso_ASelectedPoint_TakesItOut()
        {
            var curve = ThreePoints();
            curve.Select(0);
            curve.SelectAlso(1);

            curve.SelectAlso(0);

            Assert.Equal(new[] { 1 }, curve.Selection);
        }

        [Fact]
        public void SetShape_AShapeThatPointShapesDoesNotHold_ChangesNothing()
        {
            var curve = ThreePoints();
            curve.PointShapes = new[] { CurvePointShape.Smooth, CurvePointShape.Hold };
            curve.Select(1);

            curve.SetShape(CurvePointShape.Corner);
            Assert.Equal(CurvePointShape.Smooth, curve.Points[1].Shape);

            curve.SetShape(CurvePointShape.Hold);
            Assert.Equal(CurvePointShape.Hold, curve.Points[1].Shape);
        }

        [Fact]
        public void SetBend_AValueOutOfRange_ClampsItToMinusOneAndOne()
        {
            var curve = ThreePoints();

            curve.SetBend(1, 3f);
            Assert.Equal(1f, curve.Points[1].Bend);

            curve.SetBend(1, -3f);
            Assert.Equal(-1f, curve.Points[1].Bend);
        }

        [Fact]
        public void IsLooping_AnyChange_KeepsTheLastYOnTheFirst()
        {
            var curve = ThreePoints();

            curve.IsLooping = true;
            Assert.Equal(0f, curve.Points[2].Y);

            curve.Select(0);
            curve.BeginMove();
            curve.MoveSelectionBy(0f, 0.4f);
            Assert.Equal(0.4f, curve.Points[2].Y, Tolerance);

            curve.Load(new[] { Smooth(0f, 0.2f), Smooth(1f, 0.9f) });
            Assert.Equal(0.2f, curve.Points[1].Y);
        }

        [Fact]
        public void IsLooping_AMoveOfTheLastPoint_MovesTheFirst()
        {
            var curve = ThreePoints();
            curve.IsLooping = true;
            curve.Select(2);

            curve.BeginMove();
            curve.MoveSelectionBy(0f, 0.3f);

            Assert.Equal(0.3f, curve.Points[0].Y, Tolerance);
            Assert.Equal(0.3f, curve.Points[2].Y, Tolerance);
        }

        [Fact]
        public void Changed_EveryOperation_FiresOnce()
        {
            var curve = ThreePoints();
            var count = 0;
            curve.Changed += (_, _) => count++;

            void Once(System.Action operation)
            {
                count = 0;
                operation();
                Assert.Equal(1, count);
            }

            Once(() => curve.Add(0.25f, 0.5f));
            Once(() => curve.Select(0));
            Once(() => curve.SelectAlso(1));
            Once(() => curve.ClearSelection());
            Once(() => curve.Select(1));
            Once(() => curve.Nudge(0.01f, 0.01f));
            Once(() => curve.SetShape(CurvePointShape.Corner));
            Once(() => curve.SetBend(1, 0.5f));
            curve.BeginMove();
            Once(() => curve.MoveSelectionBy(0.05f, 0.05f));
            curve.EndMove();
            Once(() => curve.RemoveSelection());
            Once(() => curve.Load(new[] { Smooth(0f, 1f), Smooth(1f, 0f) }));
            Once(() => curve.IsLooping = true);
        }

        [Fact]
        public void Load_AShapeOutsidePointShapes_BecomesSmooth()
        {
            var curve = CurveEdit.Identity();
            curve.PointShapes = new[] { CurvePointShape.Smooth, CurvePointShape.Corner };

            curve.Load(new[] { Smooth(0f, 0f), new CurvePoint(0.5f, 0.5f, CurvePointShape.Hold, 0.2f), Smooth(1f, 1f) });

            Assert.Equal(CurvePointShape.Smooth, curve.Points[1].Shape);
            Assert.Equal(0.2f, curve.Points[1].Bend);
            Assert.Empty(curve.Selection);
        }

        private sealed class FloatComparer : System.Collections.Generic.IEqualityComparer<float>
        {
            public bool Equals(float x, float y) => System.Math.Abs(x - y) < Tolerance;

            public int GetHashCode(float obj) => 0;
        }
    }
}
