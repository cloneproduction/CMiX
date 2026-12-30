// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace CMiX.UI.Wheel;

// Makes the mouse wheel move a ScrollViewer by whole items. The default step is 50 pixels, which
// is not a multiple of the height of an item, so an entry is cut at the top and at the bottom.
// The wheel stops on the top of an item, also when the items have different heights.
// ItemHeight is the height of one item. Zero, the default, leaves the wheel as it is.
// ItemSpacing is the space between two items.
// VisibleItemCount, when it is above zero, makes the ScrollViewer as high as that many items.
public static class ScrollStep
{
    public static readonly AttachedProperty<double> ItemHeightProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, double>(
            "ItemHeight",
            typeof(ScrollStep));

    public static double GetItemHeight(ScrollViewer obj) => obj.GetValue(ItemHeightProperty);
    public static void SetItemHeight(ScrollViewer obj, double value) => obj.SetValue(ItemHeightProperty, value);

    public static readonly AttachedProperty<double> ItemSpacingProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, double>(
            "ItemSpacing",
            typeof(ScrollStep));

    public static double GetItemSpacing(ScrollViewer obj) => obj.GetValue(ItemSpacingProperty);
    public static void SetItemSpacing(ScrollViewer obj, double value) => obj.SetValue(ItemSpacingProperty, value);

    public static readonly AttachedProperty<int> VisibleItemCountProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, int>(
            "VisibleItemCount",
            typeof(ScrollStep));

    public static int GetVisibleItemCount(ScrollViewer obj) => obj.GetValue(VisibleItemCountProperty);
    public static void SetVisibleItemCount(ScrollViewer obj, int value) => obj.SetValue(VisibleItemCountProperty, value);

    static ScrollStep()
    {
        ItemHeightProperty.Changed.AddClassHandler<ScrollViewer>(OnItemHeightChanged);
        ItemSpacingProperty.Changed.AddClassHandler<ScrollViewer>((scroll, _) => UpdateMaxHeight(scroll));
        VisibleItemCountProperty.Changed.AddClassHandler<ScrollViewer>((scroll, _) => UpdateMaxHeight(scroll));
    }

    private static void UpdateMaxHeight(ScrollViewer scroll)
    {
        var step = GetItemHeight(scroll);
        var count = GetVisibleItemCount(scroll);

        if (step > 0 && count > 0)
            scroll.MaxHeight = count * (step + GetItemSpacing(scroll)) - GetItemSpacing(scroll);
    }

    private static void OnItemHeightChanged(ScrollViewer scroll, AvaloniaPropertyChangedEventArgs e)
    {
        UpdateMaxHeight(scroll);

        scroll.RemoveHandler(InputElement.PointerWheelChangedEvent, OnPointerWheelChanged);

        if (e.GetNewValue<double>() > 0)
            scroll.AddHandler(InputElement.PointerWheelChangedEvent, OnPointerWheelChanged, RoutingStrategies.Tunnel);
    }

    private static void OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        var scroll = (ScrollViewer)sender!;

        if (e.Delta.Y == 0 || WheelStepRules.IsStep(e))
            return;

        var tops = TopsOfItems(scroll);
        if (tops.Count == 0)
            return;

        var maximum = Math.Max(0, scroll.Extent.Height - scroll.Viewport.Height);
        var target = Math.Clamp(TopBesideNearest(tops, scroll.Offset.Y, e.Delta.Y > 0 ? -1 : 1), 0, maximum);

        // At the start or at the end, and in a list that does not scroll, the wheel goes on to the
        // panel around the list.
        if (Math.Abs(target - scroll.Offset.Y) < 0.5)
            return;

        scroll.Offset = scroll.Offset.WithY(target);
        e.Handled = true;
    }

    // The tops of the items that show, from the top of the first one.
    private static List<double> TopsOfItems(ScrollViewer scroll)
    {
        if (PanelOf(scroll.Content) is not { } panel)
            return [];

        if (panel is VirtualizingPanel)
            return TopsOfEqualItems(scroll, panel.FindAncestorOfType<ItemsControl>()?.ItemCount ?? 0);

        var tops = panel.Children.Where(item => item.IsVisible).Select(item => item.Bounds.Y).ToList();
        return tops.Select(top => top - tops[0]).ToList();
    }

    // A virtualizing panel has only the items in view as children, in any order. Its items have one height.
    private static List<double> TopsOfEqualItems(ScrollViewer scroll, int count)
    {
        var pitch = PitchOfEqualItems(scroll);
        return Enumerable.Range(0, count).Select(index => index * pitch).ToList();
    }

    // The space from the top of an item of a virtualizing panel to the top of the next one. The margins of an item are its space.
    // The layout rounds them to the pixels of the display, so only a built item has the real value.
    public static double PitchOfEqualItems(ScrollViewer scroll)
    {
        var item = PanelOf(scroll.Content)?.Children.FirstOrDefault(item => item.IsVisible);
        return item?.DesiredSize.Height ?? GetItemHeight(scroll) + GetItemSpacing(scroll);
    }

    private static Panel? PanelOf(object? content) => content switch
    {
        ItemsPresenter presenter => presenter.Panel,
        ItemsControl items => items.ItemsPanelRoot,
        Panel panel => panel,
        _ => null,
    };

    // The top of the item before (-1) or after (1) the item that is nearest to the offset. Past an end, it is out of the range of the scroll.
    private static double TopBesideNearest(List<double> tops, double offset, int direction)
    {
        var nearest = Enumerable.Range(0, tops.Count).MinBy(index => Math.Abs(tops[index] - offset));
        var index = nearest + direction;
        if (index < 0)
            return double.NegativeInfinity;
        if (index >= tops.Count)
            return double.PositiveInfinity;

        return tops[index];
    }
}
