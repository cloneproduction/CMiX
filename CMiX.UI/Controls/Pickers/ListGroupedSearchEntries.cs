// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Popups.Input;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.Pickers;

// Builds the entries of a ListGroupedSearch in code: a header for each group and an entry for each item. It reads the tokens once per build.
internal sealed class ListGroupedSearchEntries
{
    // The tokens of the entries.
    // An entry keeps PaddingControl: its parts are not parts of a content panel. An entry with a trailing control ends SpacingIcons after it.
    private sealed record EntryLook(ControlTheme? Theme, double IconSpacing, double IconSize, double ItemIndent, Thickness Padding, Thickness TrailingPadding)
    {
        // With no kind icons, the text of an item starts one step in from the text of its header.
        public static EntryLook Read(ListGroupedSearch list)
        {
            var iconSpacing = ThemeResource.Get(list, "SpacingIcon", 8.0);
            var padding = ThemeResource.Get(list, "PaddingControl", new Thickness(7, 0, 7, 2));
            var iconsSpacing = ThemeResource.Get(list, "SpacingIcons", 4.0);

            return new EntryLook(
                ThemeResource.Find<ControlTheme>(list, "ContentControlEntry"),
                iconSpacing,
                ThemeResource.Get(list, "IconSize", 16.0),
                ThemeResource.Get(list, "SpacingSM", 4.0),
                padding,
                new Thickness(padding.Left, padding.Top, iconsSpacing, padding.Bottom));
        }
    }

    private readonly ListGroupedSearch list;
    private readonly EntryLook look;

    // True when an entry of the list has a kind icon. Then an entry without one keeps an empty cell, so every text starts at the same place.
    private readonly bool hasKindIcons;

    private ListGroupedSearchEntries(ListGroupedSearch list, EntryLook look, bool hasKindIcons)
    {
        this.list = list;
        this.look = look;
        this.hasKindIcons = hasKindIcons;
    }

    internal static ListGroupedSearchEntries For(ListGroupedSearch list)
    {
        return new(list, EntryLook.Read(list), list.ShownGroups.Any(group => group.Items.Any(item => HasKindIcon(list, KindOf(group, item)))));
    }

    // A header is text only.
    internal ContentControl HeaderEntry(PickerGroup group)
    {
        var panel = new DockPanel { HorizontalSpacing = look.IconSpacing };
        panel.Children.Add(TextOf(group.Header));

        var entry = Entry(panel);
        entry.Classes.Add("header");
        DimWhenEmpty(entry, group);
        return entry;
    }

    // With kind icons, an entry starts with its kind icon, so its text starts where the text of every other entry starts.
    internal ContentControl EntryOfItem(PickerGroup group, PickerItem item)
    {
        if (!hasKindIcons)
            return EntryOfItemIndented(item, look.ItemIndent, null);

        return EntryOfItemIndented(item, 0, KindCellOf(KindOf(group, item)));
    }

    private static object? KindOf(PickerGroup group, PickerItem item) => item.Kind ?? group.Kind;

    // The icon of the kind, or an empty cell of the same width when the kind has no icon.
    private Control KindCellOf(object? kind)
    {
        var icon = KindIconOf(list, kind);
        if (icon is not null)
            return icon;

        return new Control { Width = look.IconSize };
    }

    private static TextBlock TextOf(string text) =>
        new() { Text = text, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };

    private static bool HasKindIcon(ListGroupedSearch list, object? kind) => list.KindIconKey?.Invoke(kind) is not null;

    // The icon takes the foreground of its entry, as the text does. A brush of the kind is a local value, so it wins over the style of the entry.
    private static AppIcon? KindIconOf(ListGroupedSearch list, object? kind)
    {
        if (!HasKindIcon(list, kind))
            return null;

        var icon = new AppIcon { IconKey = list.KindIconKey!(kind)!, VerticalAlignment = VerticalAlignment.Center };
        var brush = list.KindIconBrush?.Invoke(kind);
        if (brush is not null)
            icon.Foreground = brush;

        return icon;
    }

    private static void DimWhenEmpty(ContentControl entry, PickerGroup group)
    {
        if (group.HasEnabledItems)
            return;

        entry.Classes.Add("dimmed");
    }

    private ContentControl EntryOfItemIndented(PickerItem item, double indent, Control? kindCell)
    {
        var panel = new DockPanel { Margin = new Thickness(indent, 0, 0, 0), HorizontalSpacing = look.IconSpacing };
        var trailing = list.TrailingContent?.Invoke(item);
        if (trailing is not null)
        {
            DockPanel.SetDock(trailing, Dock.Right);
            trailing.Classes.Add(PopupPressDrag.TrailingClass);
            panel.Children.Add(trailing);
        }

        if (item.TypeLabel is not null)
            panel.Children.Add(TypeLabelOf(item.TypeLabel));

        if (item.Group is not null)
            panel.Children.Add(OpensMark());

        if (kindCell is not null)
            panel.Children.Add(kindCell);

        panel.Children.Add(TextOf(item.Text));

        var entry = Entry(panel);
        if (trailing is not null)
            entry.Padding = look.TrailingPadding;
        if (!item.IsEnabled)
            entry.Classes.Add("disabled");

        return entry;
    }

    // The chevron at the right end of an entry with a group.
    private static Chevron OpensMark()
    {
        var chevron = new Chevron { VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(chevron, Dock.Right);
        return chevron;
    }

    private static TextBlock TypeLabelOf(string text)
    {
        var label = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(label, Dock.Right);
        label.Bind(TextBlock.ForegroundProperty, label.GetResourceObservable("TextMutedBrush"));
        return label;
    }

    // An entry has the look of Entry. The classes entry, header, highlighted, disabled and dimmed are for the styles of this list. A trailing control has the class trailing.
    private ContentControl Entry(Control content)
    {
        var entry = new ContentControl { Content = content, Padding = look.Padding };
        if (look.Theme is not null)
            entry.Theme = look.Theme;
        entry.Classes.Add("entry");
        return entry;
    }
}
