// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Drag;
using CMiX.UI.KeyHints;
using CMiX.UI.Menus;
using CMiX.UI.Values;

namespace CMiX.UI.Entries
{
    // The key hints of the parts of a card header and of an entry, and of the buttons of a header. They say what a press does today.
    public static class EntryKeyHints
    {
        public const string DoubleClick = "Double click";

        public static readonly IReadOnlyList<KeyHint> Hide = new[] { new KeyHint(ValueKeyHints.Click, "hide") };

        public static readonly IReadOnlyList<KeyHint> Show = new[] { new KeyHint(ValueKeyHints.Click, "show") };

        public static readonly IReadOnlyList<KeyHint> Remove = new[] { new KeyHint(ValueKeyHints.Click, "remove") };

        private static readonly KeyHint Open = new(ValueKeyHints.Click, "open");
        private static readonly KeyHint Select = new(ValueKeyHints.Click, "select");
        private static readonly KeyHint SelectAndOpen = new(ValueKeyHints.Click, "select and open");
        private static readonly KeyHint Rename = new(DoubleClick, "rename");

        // A card opens and closes on a click on its icons. A click on its empty area selects it and opens or closes it.
        public static EntryPartHints OfCard(Card card)
        {
            var move = MoveOf(card);
            var menu = MenuOf(card);
            KeyHint? rename = null;
            if (card.IsNameEditable)
                rename = Rename;

            var icon = HintsOf(Open, null, null, menu);
            return new EntryPartHints(icon, icon, HintsOf(Select, move, rename, menu), HintsOf(SelectAndOpen, move, null, menu));
        }

        // An entry has nothing to open: a click on its icons or its empty area selects it.
        public static EntryPartHints OfEntry(Control entry, EntryContent content)
        {
            var move = MoveOf(entry);
            var menu = MenuOf(entry);
            KeyHint? rename = null;
            if (!content.IsReadOnly)
                rename = Rename;

            var empty = HintsOf(Select, move, null, menu);
            return new EntryPartHints(empty, empty, HintsOf(Select, move, rename, menu), empty);
        }

        // The item moves only in a list that can move its items.
        private static KeyHint? MoveOf(Control item)
        {
            if (ListBoxReorder.CanMove(item))
                return ValueKeyHints.Move;

            return null;
        }

        // The item has a menu when it has a context menu or a menu of the ContextMenuOpener.
        private static KeyHint? MenuOf(Control item)
        {
            if (item.ContextMenu != null || ContextMenuOpener.HasMenu(item))
                return ValueKeyHints.Menu;

            return null;
        }

        // The click of the part first, then the move and the rename that the part takes, then the menu. A null hint is left out.
        private static IReadOnlyList<KeyHint> HintsOf(KeyHint click, KeyHint? move, KeyHint? rename, KeyHint? menu) =>
            new[] { click, move, rename, menu }.OfType<KeyHint>().ToArray();
    }
}
