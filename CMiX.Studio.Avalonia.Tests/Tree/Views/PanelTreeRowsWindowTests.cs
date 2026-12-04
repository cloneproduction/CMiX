// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels.Tree.Layout;
using CMiX.Studio.Avalonia.ViewModels.Tree.Rows;
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Views
{
    // A big tree: only the rows near the view of the scroller have a control.
    public class PanelTreeRowsWindowTests : IDisposable
    {
        private const int Layers = 200;

        private readonly Scene scene = CreateScene([Layers]);
        private readonly Window window;
        private readonly PanelProjectTree view;

        public PanelTreeRowsWindowTests()
        {
            TestServiceProviderFactory.ExpandAll(scene.Tree);
            var screen = TreeTestScreen.Show(scene.Tree, 400, 600);
            view = screen.View;
            window = screen.Window;
        }

        public void Dispose() => window.Close();

        private PanelTreeRows Panel => view.Rows;

        private ScrollViewer Scroller => view.GetVisualDescendants().OfType<ScrollViewer>().First(scroller => scroller.Name == "scroller");

        private TreePlace LastPlace => Panel.Layout.Places[^1];

        // The window is the view and half a view above and below it.
        private int MostRowsInTheWindow => (int)Math.Ceiling(2 * Scroller.Viewport.Height / Panel.Sizes.Pitch) + 2;

        [AvaloniaFact]
        public void RealizedRows_ABigTreeInASmallView_HaveOnlyTheRowsNearTheView()
        {
            Assert.True(Panel.Layout.Places.Count > Layers);
            Assert.InRange(Panel.RealizedRows.Count(), 1, MostRowsInTheWindow);
            Assert.NotNull(Panel.RealizedRowOf(Panel.Layout.Places[0].Key));
            Assert.Null(Panel.RealizedRowOf(LastPlace.Key));
        }

        [AvaloniaFact]
        public void RowOf_ARowOutsideTheWindow_MakesItsControlAtItsPlace()
        {
            var row = Assert.IsType<RowTree>(Panel.RowOf(LastPlace.Key));

            Assert.Same(row, Panel.RealizedRowOf(LastPlace.Key));
            Assert.Equal(LastPlace.Y, row.Box.TranslatePoint(default, Panel)!.Value.Y);
            Assert.Equal(LastPlace, row.Place);
        }

        [AvaloniaFact]
        public void OnScrollChanged_AScrollToTheEnd_MovesTheControlsToTheRowsInView()
        {
            Scroller.Offset = new Vector(0, Scroller.Extent.Height);
            window.Settle();

            Assert.NotNull(Panel.RealizedRowOf(LastPlace.Key));
            Assert.Null(Panel.RealizedRowOf(Panel.Layout.Places[0].Key));
            Assert.InRange(Panel.RealizedRows.Count(), 1, MostRowsInTheWindow);
        }
    }
}
