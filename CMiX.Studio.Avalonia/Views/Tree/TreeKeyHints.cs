// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;
using CMiX.Studio.Avalonia.Settings.Shortcuts;
using CMiX.UI.Converters;
using CMiX.UI.KeyHints;
using CMiX.UI.Values;

namespace CMiX.Studio.Avalonia.Views.Tree
{
    // A gesture comes from the shortcut map, so a changed key shows correctly.
    // Idle shows only what fits one line of a panel of the usual width.
    public static class TreeKeyHints
    {
        public const string Arrows = "Arrows";
        public static readonly string Escape = ValueKeyHints.Escape;
        public static readonly string Enter = ValueKeyHints.Enter;
        public static readonly string ShiftEnter = TextOf(Key.Enter, KeyModifiers.Shift);
        public static readonly string Down = TextOf(Key.Down);

        private static string TextOf(Key key, KeyModifiers modifiers = KeyModifiers.None) =>
            KeyGestureToTextConverter.TextOf(new KeyGesture(key, modifiers));

        public static IReadOnlyList<KeyHint> For(TreeHintMode mode, ShortcutMap shortcuts)
        {
            IEnumerable<KeyHint?> hints = mode switch
            {
                TreeHintMode.Search => new[]
                {
                    new KeyHint(Enter, "next"),
                    new KeyHint(ShiftEnter, "previous") { Modifiers = KeyModifiers.Shift },
                    new KeyHint(Down, "to tree"),
                    new KeyHint(Escape, "clear")
                },
                TreeHintMode.Filter => new[]
                {
                    new KeyHint(Escape, "clear search"),
                    KeyHint.Of("edit search", shortcuts[ShortcutCommands.TreeSearch]),
                    new KeyHint(Arrows, "move"),
                    KeyHint.Of("select", shortcuts[ShortcutCommands.TreeOpen]),
                    KeyHint.Of("menu", shortcuts[ShortcutCommands.TreeMenu])
                },
                TreeHintMode.Grab => new[]
                {
                    new KeyHint(new[] { ValueKeyHints.Click, Enter }, "place"),
                    ValueKeyHints.Cancel,
                    new KeyHint(Arrows, "valid places"),
                    KeyHint.Of("open entry", shortcuts[ShortcutCommands.TreeExpand])
                },
                _ => new[]
                {
                    new KeyHint(Arrows, "move"),
                    KeyHint.Of("select", shortcuts[ShortcutCommands.TreeOpen]),
                    KeyHint.Of("open", shortcuts[ShortcutCommands.TreeExpand]),
                    KeyHint.Of("menu", shortcuts[ShortcutCommands.TreeMenu]),
                    KeyHint.Of("add", shortcuts[ShortcutCommands.ListAdd]),
                    KeyHint.Of("inspect", shortcuts[ShortcutCommands.TreeInspect]),
                    KeyHint.Of("undo", shortcuts[ShortcutCommands.EditUndo])
                }
            };

            return hints.OfType<KeyHint>().ToList();
        }
    }
}
