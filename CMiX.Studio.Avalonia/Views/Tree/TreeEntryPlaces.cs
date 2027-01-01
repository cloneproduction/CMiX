// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.Studio.Avalonia.Tree.Layout;

namespace CMiX.Studio.Avalonia.Views.Tree;

// Where each child of the panel of the entries goes, and its height.
internal static class TreeEntryPlaces
{
    // The top of an entry in the layout. TreeEntrySlide slides its render to it.
    public static readonly AttachedProperty<double> TopProperty =
        AvaloniaProperty.RegisterAttached<Control, double>("Top", typeof(TreeEntryPlaces));

    public static double GetTop(Control entry) => entry.GetValue(TopProperty);

    public static void SetTop(Control entry, double top) => entry.SetValue(TopProperty, top);

    public static Rect RectOf(Control child, double width, TreeSizes sizes) => child switch
    {
        FrameTreeOutline outline => outline.RectIn(width),
        FrameTreeAdd line => line.RectIn(width, sizes.Gap),
        _ => new Rect(0, ArrangeTopOf(child, sizes), width, HeightOf(child, sizes))
    };

    public static double HeightOf(Control child, TreeSizes sizes)
    {
        if (child is FrameTreeCard { Place: { } place })
            return place.AreaHeight;
        if (child is EntryTree)
            return sizes.EntryHeight + sizes.Gap;

        return sizes.EntryHeight;
    }

    // An entry takes half of the gap above its box and half below it.
    private static double ArrangeTopOf(Control child, TreeSizes sizes) => child is EntryTree ? TopOf(child) - sizes.Gap / 2 : TopOf(child);

    private static double TopOf(Control child) => child is FrameTreeCard { Place: { } place } ? place.Y : GetTop(child);
}
