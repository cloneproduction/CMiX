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

namespace CMiX.UI.Controls.Pickers
{
    // Builds the entries of a ListGroupedSearch in code: a header for each group and an entry for each item. It reads the tokens once per build.
    internal sealed class ListGroupedSearchEntries
    {
        // The tokens of the entries.
        // An entry keeps PaddingControl: its parts are not parts of a content panel. An entry with a trailing control ends SpacingIcons after it.
        private sealed record EntryLook(ControlTheme? Theme, double IconSpacing, double IconSize, double ItemIndent, Thickness Padding, Thickness TrailingPadding)
        {
            // The text of an item starts under the text of its header: after the chevron and its gap, or a step in when there is no chevron.
            public static EntryLook Read(ListGroupedSearch list)
            {
                var iconSpacing = ThemeResource.Get(list, "SpacingIcon", 8.0);
                var iconSize = ThemeResource.Get(list, "IconSize", 16.0);
                var itemIndent = ThemeResource.Get(list, "SpacingSM", 4.0);
                if (list.Collapsible)
                    itemIndent = iconSize + iconSpacing;

                var padding = ThemeResource.Get(list, "PaddingControl", new Thickness(7, 0, 7, 2));
                var iconsSpacing = ThemeResource.Get(list, "SpacingIcons", 4.0);

                return new EntryLook(
                    ThemeResource.Find<ControlTheme>(list, "ContentControlEntry"),
                    iconSpacing,
                    iconSize,
                    itemIndent,
                    padding,
                    new Thickness(padding.Left, padding.Top, iconsSpacing, padding.Bottom));
            }
        }

        private readonly ListGroupedSearch list;
        private readonly EntryLook look;

        // True when a group of the list has a kind icon. Then a group without one keeps an empty cell, so every text starts at the same place.
        private readonly bool hasKindIcons;

        private ListGroupedSearchEntries(ListGroupedSearch list, EntryLook look, bool hasKindIcons)
        {
            this.list = list;
            this.look = look;
            this.hasKindIcons = hasKindIcons;
        }

        internal static ListGroupedSearchEntries For(ListGroupedSearch list)
        {
            var groups = list.Groups ?? Array.Empty<PickerGroup>();
            return new(list, EntryLook.Read(list), groups.SelectMany(GroupAndNested).Any(group => HasKindIcon(list, group)));
        }

        // The group and the groups of its items, at every depth.
        private static IEnumerable<PickerGroup> GroupAndNested(PickerGroup group) =>
            new[] { group }.Concat(group.Items.Where(item => item.OpensGroup).SelectMany(item => GroupAndNested(item.Group!)));

        // The chevron of a header. A list that is not collapsible shows the name of the category only, with no chevron.
        internal Chevron? ChevronOf(PickerGroup group)
        {
            if (!list.Collapsible)
                return null;

            return new Chevron { IsOpen = list.IsOpen(group), VerticalAlignment = VerticalAlignment.Center };
        }

        internal ContentControl HeaderEntry(PickerGroup group, Chevron? chevron)
        {
            var panel = new DockPanel { HorizontalSpacing = look.IconSpacing };
            if (chevron is not null)
                panel.Children.Add(chevron);

            AddKindAndText(panel, group, group.Header);

            var entry = Entry(panel);
            entry.Classes.Add("header");
            DimWhenEmpty(entry, group);
            return entry;
        }

        // The entry of a group whose items open beside it: the kind icon, the header, and the arrow of a submenu at the end.
        internal ContentControl GroupEntryOpensBeside(PickerGroup group) => EntryOpensBeside(group, group.Header);

        // The entry of an item that opens its group beside it. It has the look of the entry of a group, with the text of the item.
        internal ContentControl ItemEntryOpensBeside(PickerItem item) => EntryOpensBeside(item.Group!, item.Text);

        internal ContentControl EntryOfItem(PickerItem item) => EntryOfItemIndented(item, look.ItemIndent);

        // An entry of the card that opens beside a group. The card has no header, so the text is not indented.
        internal ContentControl CardEntry(PickerItem item) => EntryOfItemIndented(item, 0);

        private ContentControl EntryOpensBeside(PickerGroup group, string text)
        {
            var panel = new DockPanel { HorizontalSpacing = look.IconSpacing };
            var arrow = new Chevron { VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(arrow, Dock.Right);
            panel.Children.Add(arrow);

            AddKindAndText(panel, group, text);

            var entry = Entry(panel);
            entry.Classes.Add("opens");
            DimWhenEmpty(entry, group);
            return entry;
        }

        private void AddKindAndText(DockPanel panel, PickerGroup group, string text)
        {
            var icon = KindIconOf(list, group);
            if (icon is not null)
                panel.Children.Add(icon);
            else if (hasKindIcons)
                panel.Children.Add(new Control { Width = look.IconSize });

            panel.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
        }

        private static bool HasKindIcon(ListGroupedSearch list, PickerGroup group) => list.KindIconKey?.Invoke(group.Kind) is not null;

        // The icon takes the foreground of its entry, as the text does.
        private static AppIcon? KindIconOf(ListGroupedSearch list, PickerGroup group)
        {
            if (!HasKindIcon(list, group))
                return null;

            return new AppIcon { IconKey = list.KindIconKey!(group.Kind)!, VerticalAlignment = VerticalAlignment.Center };
        }

        private static void DimWhenEmpty(ContentControl entry, PickerGroup group)
        {
            if (group.HasEnabledItems)
                return;

            entry.Classes.Add("dimmed");
        }

        private ContentControl EntryOfItemIndented(PickerItem item, double indent)
        {
            var panel = new DockPanel { Margin = new Thickness(indent, 0, 0, 0), HorizontalSpacing = look.IconSpacing };
            var trailing = list.TrailingContent?.Invoke(item);
            if (trailing is not null)
            {
                DockPanel.SetDock(trailing, Dock.Right);
                trailing.Classes.Add(PopupPressDrag.TrailingClass);
                panel.Children.Add(trailing);
            }

            panel.Children.Add(new TextBlock { Text = item.Text, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });

            var entry = Entry(panel);
            if (trailing is not null)
                entry.Padding = look.TrailingPadding;
            if (!item.IsEnabled)
                entry.Classes.Add("disabled");

            return entry;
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
}
