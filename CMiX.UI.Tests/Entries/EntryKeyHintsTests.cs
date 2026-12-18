// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Entries;
using CMiX.UI.KeyHints;
using CMiX.UI.Menus;
using Xunit;

namespace CMiX.UI.Tests.Entries
{
    // The hints of each part say what a press on the part does today. Only the move depends on the list.
    public class EntryKeyHintsTests
    {
        private static string[] Words(IReadOnlyList<KeyHint> hints) => hints.Select(hint => hint.Words).ToArray();

        [AvaloniaFact]
        public void OfCard_EachPart_SaysWhatAPressDoes()
        {
            var hints = EntryKeyHints.OfCard(new Card());

            Assert.Equal(new[] { "open" }, Words(hints.Disclosure));
            Assert.Equal(new[] { "open" }, Words(hints.KindIcon));
            Assert.Equal(new[] { "select" }, Words(hints.Name));
            Assert.Equal(new[] { "select and open" }, Words(hints.Empty));
        }

        [AvaloniaFact]
        public void OfCard_ANameThatCanRename_AddsTheRenameToTheName()
        {
            var hints = EntryKeyHints.OfCard(new Card { IsNameEditable = true });

            Assert.Equal(new[] { "select", "rename" }, Words(hints.Name));
            Assert.Equal(EntryKeyHints.DoubleClick, hints.Name[1].Keys.Single());
            Assert.Equal(new[] { "select and open" }, Words(hints.Empty));
        }

        [AvaloniaFact]
        public void OfCard_AMenu_AddsTheMenuToEveryPart()
        {
            var card = new Card();
            ContextMenuOpener.Attach(card, () => new ContextMenu());

            var hints = EntryKeyHints.OfCard(card);

            Assert.All(new[] { hints.Disclosure, hints.KindIcon, hints.Name, hints.Empty }, part => Assert.Equal("menu", part[^1].Words));
        }

        [AvaloniaFact]
        public void OfCard_AnOpenerMenu_AddsTheMenuToEveryPart()
        {
            var card = new Card();
            ContextMenuOpener.Attach(card, () => new ContextMenu());

            var hints = EntryKeyHints.OfCard(card);

            Assert.All(new[] { hints.Disclosure, hints.KindIcon, hints.Name, hints.Empty }, part => Assert.Equal("menu", part[^1].Words));
        }

        [AvaloniaFact]
        public void OfEntry_AnEntry_SelectsOnTheIconsAndTheEmptyArea()
        {
            var hints = EntryKeyHints.OfEntry(new Border(), new EntryContent());

            Assert.Equal(new[] { "select" }, Words(hints.Empty));
            Assert.Same(hints.Empty, hints.Disclosure);
            Assert.Same(hints.Empty, hints.KindIcon);
            Assert.Equal(new[] { "select", "rename" }, Words(hints.Name));
        }

        [AvaloniaFact]
        public void OfEntry_AReadOnlyName_HasNoRename()
        {
            var hints = EntryKeyHints.OfEntry(new Border(), new EntryContent { IsReadOnly = true });

            Assert.Equal(new[] { "select" }, Words(hints.Name));
        }
    }
}
