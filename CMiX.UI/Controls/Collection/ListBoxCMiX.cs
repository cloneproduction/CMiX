// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.UI.Drag;
using CMiX.UI.Themes;
using CMiX.UI.Wheel;

namespace CMiX.UI.Controls.Collection;

public partial class ListBoxCMiX : ListBox
{
    protected override Type StyleKeyOverride => typeof(ListBoxCMiX);

    static ListBoxCMiX()
    {
        MinItemCountProperty.Changed.AddClassHandler<ListBoxCMiX>((list, _) => list.UpdateHeight());
        ShownItemCountProperty.Changed.AddClassHandler<ListBoxCMiX>((list, _) => list.UpdateHeight());
    }

    // The least number of whole entries that the list shows, for example the token ListVisibleItems. The user
    // can make the list taller, entry by entry, but not below this. Zero leaves the height to MinHeight.
    public static readonly StyledProperty<int> MinItemCountProperty =
        AvaloniaProperty.Register<ListBoxCMiX, int>(nameof(MinItemCount));

    public int MinItemCount
    {
        get => GetValue(MinItemCountProperty);
        set => SetValue(MinItemCountProperty, value);
    }

    // The number of whole entries that the user gave the list. A resize that is kept writes it. The list never
    // shows less than MinItemCount. It has no effect when MinItemCount is zero.
    public static readonly StyledProperty<int> ShownItemCountProperty =
        AvaloniaProperty.Register<ListBoxCMiX, int>(nameof(ShownItemCount), defaultBindingMode: BindingMode.TwoWay);

    public int ShownItemCount
    {
        get => GetValue(ShownItemCountProperty);
        set => SetValue(ShownItemCountProperty, value);
    }

    // The colour of the icon of each entry. Null keeps the grey icon.
    public static readonly StyledProperty<IBrush?> ItemIconBrushProperty =
        AvaloniaProperty.Register<ListBoxCMiX, IBrush?>(nameof(ItemIconBrush));

    public IBrush? ItemIconBrush
    {
        get => GetValue(ItemIconBrushProperty);
        set => SetValue(ItemIconBrushProperty, value);
    }

    // The height of an entry, the space between two entries and the space above and below the entries, from the
    // tokens ControlHeightMD and SpacingItem and the padding of the scroll viewer of the template. Before the
    // list has its template there is no scroll viewer.
    private bool TryGetMetrics(out double entryHeight, out double spacing, out double verticalMargin)
    {
        entryHeight = 0;
        spacing = 0;
        verticalMargin = 0;

        if (ScrollViewer is null)
            return false;

        if (!ThemeResource.TryGet<double>(this, "ControlHeightMD", out var height))
            return false;

        if (!ThemeResource.TryGet<double>(this, "SpacingItem", out var gap))
            return false;

        entryHeight = height;
        spacing = gap;
        verticalMargin = ScrollViewer.Padding.Top + ScrollViewer.Padding.Bottom;
        return true;
    }

    // The height of count entries, the gaps between them and the padding above and below them.
    public static double HeightOfEntries(int count, double entryHeight, double gap, double padding) =>
        count * entryHeight + Math.Max(0, count - 1) * gap + padding;

    private void UpdateHeight()
    {
        if (MinItemCount <= 0 || !TryGetMetrics(out var entryHeight, out var spacing, out var verticalMargin))
            return;

        MinHeight = HeightOfEntries(MinItemCount, entryHeight, spacing, verticalMargin);

        if (Bd is not null)
            Bd.Height = HeightOfEntries(Math.Max(MinItemCount, ShownItemCount), entryHeight, spacing, verticalMargin);
    }

    // The nearest height that shows a whole number of entries.
    private double SnapHeight(double height)
    {
        if (!TryGetMetrics(out var entryHeight, out var spacing, out var verticalMargin) || entryHeight <= 0)
            return height;

        var entries = EntriesIn(height, entryHeight, spacing, verticalMargin);
        return HeightOfEntries(entries, entryHeight, spacing, verticalMargin);
    }

    // The number of whole entries that is nearest to the height.
    private static int EntriesIn(double height, double entryHeight, double gap, double padding) =>
        (int)Math.Max(0, Math.Round((height - padding + gap) / (entryHeight + gap)));

    private void KeepShownItemCount()
    {
        if (Bd is null || MinItemCount <= 0)
            return;

        if (!TryGetMetrics(out var entryHeight, out var spacing, out var verticalMargin) || entryHeight <= 0)
            return;

        SetCurrentValue(ShownItemCountProperty, EntriesIn(Bd.Height, entryHeight, spacing, verticalMargin));
    }

    Border? Border { get; set; }
    Border? Bd { get; set; }
    ScrollViewer? ScrollViewer { get; set; }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        if (Border is not null)
            Border.RemoveHandler(PointerPressedEvent, Border_PointerPressed);

        if (Bd is not null)
            Bd.RemoveHandler(PointerWheelChangedEvent, Bd_PointerWheelChanged);

        Border = e.NameScope.Find<Border>("resizeBorder");
        Bd = e.NameScope.Find<Border>("Bd");
        ScrollViewer = e.NameScope.Find<ScrollViewer>("PART_ScrollViewer");

        if (Border is not null)
            Border.AddHandler(PointerPressedEvent, Border_PointerPressed, RoutingStrategies.Tunnel);

        if (Bd is not null)
        {
            Bd.Height = Bd.MinHeight;
            UpdateHeight();
            Bd.AddHandler(PointerWheelChangedEvent, Bd_PointerWheelChanged, RoutingStrategies.Tunnel);
        }
    }

    // Scroll the parent when the inner scroll viewer is at its limit.
    private void Bd_PointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (WheelStepRules.IsStep(e))
            return;

        var scrollViewer = Bd?.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();

        if (scrollViewer is null)
            return;

        var scrollPos = scrollViewer.Offset.Y;
        var scrollableHeight = Math.Max(0, scrollViewer.Extent.Height - scrollViewer.Viewport.Height);

        if ((scrollPos >= scrollableHeight && e.Delta.Y < 0)
            || (scrollPos <= 0 && e.Delta.Y > 0))
        {
            e.Handled = true;
            var parentScrollViewer = this.FindAncestorOfType<ScrollViewer>();
            if (parentScrollViewer is not null)
            {
                var offset = parentScrollViewer.Offset;
                parentScrollViewer.Offset = offset.WithY(offset.Y - e.Delta.Y * 50);
            }
        }
    }

    private void Border_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (Border is null || Bd is null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        ResizeDrag.StartAndKeep(this, Border, Bd, SnapHeight, KeepShownItemCount, e);
    }
}
