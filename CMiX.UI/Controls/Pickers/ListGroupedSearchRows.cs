// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.Pickers
{
    // Builds the rows of a ListGroupedSearch in code: a header for each group and a row for each item. It reads the tokens once per build.
    internal sealed class ListGroupedSearchRows
    {
        // The tokens of the rows.
        private sealed record RowLook(ControlTheme? Theme, double IconSpacing, double ItemIndent)
        {
            // The text of an item starts under the text of its header: after the chevron and its gap, or a step in when there is no chevron.
            public static RowLook Read(ListGroupedSearch list)
            {
                var iconSpacing = ThemeResource.Get(list, "SpacingIcon", 8.0);
                var iconSize = ThemeResource.Get(list, "IconSize", 14.0);
                var itemIndent = ThemeResource.Get(list, "SpacingSM", 4.0);
                if (list.Collapsible)
                    itemIndent = iconSize + iconSpacing;

                return new RowLook(
                    ThemeResource.Find<ControlTheme>(list, "ContentControlEntry"),
                    iconSpacing,
                    itemIndent);
            }
        }

        private readonly ListGroupedSearch list;
        private readonly RowLook look;

        private ListGroupedSearchRows(ListGroupedSearch list, RowLook look)
        {
            this.list = list;
            this.look = look;
        }

        internal static ListGroupedSearchRows For(ListGroupedSearch list) => new(list, RowLook.Read(list));

        // The chevron of a header. A list that is not collapsible shows the name of the category only, with no chevron.
        internal Chevron? ChevronOf(PickerGroup group)
        {
            if (!list.Collapsible)
                return null;

            return new Chevron { IsOpen = list.IsOpen(group), VerticalAlignment = VerticalAlignment.Center };
        }

        internal ContentControl HeaderRow(PickerGroup group, Chevron? chevron)
        {
            var panel = new DockPanel { HorizontalSpacing = look.IconSpacing };
            if (chevron != null)
                panel.Children.Add(chevron);

            AddKindAndHeader(panel, group);

            var row = Row(panel);
            row.Classes.Add("header");
            DimWhenEmpty(row, group);
            return row;
        }

        // The row of a group whose items open beside it: the kind icon, the header, and the arrow of a submenu at the end.
        internal ContentControl GroupRowOpensBeside(PickerGroup group)
        {
            var panel = new DockPanel { HorizontalSpacing = look.IconSpacing };
            var arrow = new Chevron { VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(arrow, Dock.Right);
            panel.Children.Add(arrow);

            AddKindAndHeader(panel, group);

            var row = Row(panel);
            row.Classes.Add("opens");
            DimWhenEmpty(row, group);
            return row;
        }

        internal ContentControl ItemRow(PickerItem item) => ItemRowIndented(item, look.ItemIndent);

        // A row of the card that opens beside a group. The card has no header, so the text is not indented.
        internal ContentControl CardRow(PickerItem item) => ItemRowIndented(item, 0);

        private void AddKindAndHeader(DockPanel panel, PickerGroup group)
        {
            var brush = list.KindBrush?.Invoke(group.Kind);
            var iconKey = list.KindIconKey?.Invoke(group.Kind);
            if (brush != null && iconKey != null)
                panel.Children.Add(new AppIcon { IconKey = iconKey, CategoryBrush = brush, VerticalAlignment = VerticalAlignment.Center });

            panel.Children.Add(new TextBlock { Text = group.Header, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
        }

        private static void DimWhenEmpty(ContentControl row, PickerGroup group)
        {
            if (group.HasEnabledItems)
                return;

            row.Classes.Add("dimmed");
            IconState.SetIsMuted(row, true);
        }

        private ContentControl ItemRowIndented(PickerItem item, double indent)
        {
            var panel = new DockPanel { Margin = new Thickness(indent, 0, 0, 0) };
            panel.Children.Add(new TextBlock { Text = item.Text, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });

            var row = Row(panel);
            if (!item.IsEnabled)
                row.Classes.Add("disabled");

            return row;
        }

        // A row has the look of Entry. The classes entry, header, highlighted, disabled and dimmed are for the styles of this list.
        private ContentControl Row(Control content)
        {
            var row = new ContentControl { Content = content };
            if (look.Theme != null)
                row.Theme = look.Theme;
            row.Classes.Add("entry");
            return row;
        }
    }
}
