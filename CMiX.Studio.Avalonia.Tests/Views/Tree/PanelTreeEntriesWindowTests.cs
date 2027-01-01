// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Views.Tree;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree;

// A big tree: only the entries near the view of the scroller have a control.
public class PanelTreeEntriesWindowTests : IDisposable
{
    private const int Layers = 200;

    private readonly Scene scene = CreateScene([Layers]);
    private readonly Window window;
    private readonly PanelProjectTree view;

    public PanelTreeEntriesWindowTests()
    {
        TestServiceProviderFactory.ExpandAll(scene.Tree);
        var screen = TreeTestScreen.Show(scene.Tree, 400, 600);
        view = screen.View;
        window = screen.Window;
    }

    public void Dispose() => window.Close();

    private PanelTreeEntries Panel => view.Entries;

    private ScrollViewer Scroller => view.GetVisualDescendants().OfType<ScrollViewer>().First(scroller => scroller.Name == "scroller");

    private TreePlace LastPlace => Panel.Layout.Places[^1];

    // The window is the view and half a view above and below it.
    private int MostEntriesInTheWindow => (int)Math.Ceiling(2 * Scroller.Viewport.Height / Panel.Sizes.Pitch) + 2;

    [AvaloniaFact]
    public void RealizedEntries_ABigTreeInASmallView_HaveOnlyTheEntriesNearTheView()
    {
        Assert.True(Panel.Layout.Places.Count > Layers);
        Assert.InRange(Panel.Controls.RealizedEntries.Count(), 1, MostEntriesInTheWindow);
        Assert.NotNull(Panel.Controls.RealizedEntryOf(Panel.Layout.Places[0].Key));
        Assert.Null(Panel.Controls.RealizedEntryOf(LastPlace.Key));
    }

    [AvaloniaFact]
    public void EntryOf_AnEntryOutsideTheWindow_MakesItsControlAtItsPlace()
    {
        var entry = Assert.IsType<EntryTree>(Panel.EntryOf(LastPlace.Key));

        Assert.Same(entry, Panel.Controls.RealizedEntryOf(LastPlace.Key));
        Assert.Equal(LastPlace.Y, entry.Box.TranslatePoint(default, Panel)!.Value.Y);
        Assert.Equal(LastPlace, entry.Place);
    }

    [AvaloniaFact]
    public void OnScrollChanged_AScrollToTheEnd_MovesTheControlsToTheEntriesInView()
    {
        Scroller.Offset = new Vector(0, Scroller.Extent.Height);
        window.Settle();

        Assert.NotNull(Panel.Controls.RealizedEntryOf(LastPlace.Key));
        Assert.Null(Panel.Controls.RealizedEntryOf(Panel.Layout.Places[0].Key));
        Assert.InRange(Panel.Controls.RealizedEntries.Count(), 1, MostEntriesInTheWindow);
    }

    [AvaloniaFact]
    public void SetTop_OnAnEntry_ArrangesThePanelAgain()
    {
        var entry = Panel.Controls.RealizedEntries.First();
        Assert.True(Panel.IsArrangeValid);

        TreeEntryPlaces.SetTop(entry, TreeEntryPlaces.GetTop(entry) + 10);

        Assert.False(Panel.IsArrangeValid);
    }
}
