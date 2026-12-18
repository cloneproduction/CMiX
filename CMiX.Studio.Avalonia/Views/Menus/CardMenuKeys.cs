// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Views.Tree.Input.Focus;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Modes;

namespace CMiX.Studio.Avalonia.Views.Menus
{
    // A key on the header of a card runs the entry of the menu of the card with that gesture. List.Add presses the add button of the list.
    public static class CardMenuKeys
    {
        public static void WireTo(Card card, EntryMenuKind kind) =>
            card.KeyDown += (_, e) => Run(card, kind, e);

        // Only a key on the header runs an entry. A key in a text box, or while a mode of the card or of its list runs, does nothing.
        private static void Run(Card card, EntryMenuKind kind, KeyEventArgs e)
        {
            if (e.Handled || !card.IsInHeader(e.Source) || TreeFocus.IsInTextBox(e.Source) || IsInMode(card))
                return;

            var shortcuts = WindowContext.Of(card)?.Shortcuts;
            if (shortcuts == null)
                return;

            if (shortcuts[ShortcutCommands.ListAdd]?.Matches(e) == true && card.FindAncestorOfType<ListCard>() is { } list)
            {
                list.PressAddButton();
                e.Handled = true;
                return;
            }

            var context = new EntryMenuContext(ContextMenuPrefab.ListTarget(card), card.GetVisualDescendants().OfType<TextBoxEditable>().FirstOrDefault(), card);
            var action = EntryMenuActions.Of(kind).FirstOrDefault(entry => entry != null && entry.Shows(context) && shortcuts[entry.Command]?.Matches(e) == true);
            if (action == null || !action.CanRun(context))
                return;

            if (context.Place != null)
                Dispatcher.UIThread.Post(() => action.Run(context));
            e.Handled = true;
        }

        private static bool IsInMode(Card card) =>
            card.FindAncestorOfType<ListCard>() is { IsDragging: true }
            || card.GetVisualDescendants().OfType<IModeTemporary>().Any(mode => mode.IsInMode);
    }
}
