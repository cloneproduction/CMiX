// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Drag;
using CMiX.UI.KeyHints;
using CMiX.UI.Values;

namespace CMiX.UI.Entries
{
    // The key hints of the parts of a card header and of an entry, and of the buttons of a header. They say what a press does today.
    // The hosts that share the same facts share one list.
    public static class EntryKeyHints
    {
        public const string DoubleClick = "Double click";

        public static readonly IReadOnlyList<KeyHint> Hide = new[] { new KeyHint(ValueKeyHints.Click, "hide") };

        public static readonly IReadOnlyList<KeyHint> Show = new[] { new KeyHint(ValueKeyHints.Click, "show") };

        public static readonly IReadOnlyList<KeyHint> Remove = new[] { new KeyHint(ValueKeyHints.Click, "remove") };

        private static readonly KeyHint Open = new(ValueKeyHints.Click, "open");
        private static readonly KeyHint Select = new(ValueKeyHints.Click, "select");
        private static readonly KeyHint SelectAndOpen = new(ValueKeyHints.Click, "select and open");
        private static readonly KeyHint Move = new(ValueKeyHints.Drag, "move");
        private static readonly KeyHint Rename = new(DoubleClick, "rename");
        private static readonly KeyHint Menu = new(ValueKeyHints.RightClick, "menu");

        // What the item can do. A part takes some of them.
        [Flags]
        private enum Facts
        {
            None = 0,
            CanMove = 1,
            HasMenu = 2,
            CanRename = 4,
            All = CanMove | HasMenu | CanRename,
        }

        private static readonly EntryPartHints[] Cards = Enumerable.Range(0, (int)Facts.All + 1).Select(facts => CardOf((Facts)facts)).ToArray();

        private static readonly EntryPartHints[] Entries = Enumerable.Range(0, (int)Facts.All + 1).Select(facts => EntryOf((Facts)facts)).ToArray();

        // A card opens and closes on a click on its icons. A click on its empty area selects it and opens or closes it.
        public static EntryPartHints OfCard(Card card)
        {
            var facts = MoveAndMenuOf(card);
            if (card.IsNameEditable)
                facts |= Facts.CanRename;

            return Cards[(int)facts];
        }

        // An entry has nothing to open: a click on its icons or its empty area selects it.
        public static EntryPartHints OfEntry(Control entry, EntryContent content)
        {
            var facts = MoveAndMenuOf(entry);
            if (!content.IsReadOnly)
                facts |= Facts.CanRename;

            return Entries[(int)facts];
        }

        // The item moves only in a list that can move its items. The menu is the context menu of the item.
        private static Facts MoveAndMenuOf(Control item)
        {
            var facts = Facts.None;
            if (ListBoxReorder.CanMove(item))
                facts |= Facts.CanMove;
            if (item.ContextMenu != null)
                facts |= Facts.HasMenu;

            return facts;
        }

        private static EntryPartHints CardOf(Facts facts)
        {
            var icon = HintsOf(facts, Open, Facts.None);
            return new EntryPartHints(icon, icon, HintsOf(facts, Select, Facts.CanMove | Facts.CanRename), HintsOf(facts, SelectAndOpen, Facts.CanMove));
        }

        private static EntryPartHints EntryOf(Facts facts)
        {
            var empty = HintsOf(facts, Select, Facts.CanMove);
            return new EntryPartHints(empty, empty, HintsOf(facts, Select, Facts.CanMove | Facts.CanRename), empty);
        }

        // The click of the part first, then the move and the rename that the part takes, then the menu.
        private static IReadOnlyList<KeyHint> HintsOf(Facts facts, KeyHint click, Facts takes)
        {
            var hints = new List<KeyHint> { click };
            var taken = facts & takes;
            if (taken.HasFlag(Facts.CanMove))
                hints.Add(Move);
            if (taken.HasFlag(Facts.CanRename))
                hints.Add(Rename);
            if (facts.HasFlag(Facts.HasMenu))
                hints.Add(Menu);

            return hints.ToArray();
        }
    }
}
