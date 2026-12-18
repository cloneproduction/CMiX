// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;
using CMiX.Studio.Avalonia.Settings.Shortcuts;
using CMiX.UI.Converters;
using CMiX.UI.KeyHints;

namespace CMiX.Studio.Avalonia.Views.Tree
{
    // A gesture comes from the shortcut map, so a changed key shows correctly.
    // Idle shows only what fits one line of a panel of the usual width.
    public static class TreeKeyHints
    {
        public const string Arrows = "Arrows";
        public const string Click = "Click";
        public const string RightClick = "Right click";
        public static readonly string Escape = TextOf(Key.Escape);
        public static readonly string Enter = TextOf(Key.Enter);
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
                    KeyHint.Of("edit search", shortcuts["Tree.Search"]),
                    new KeyHint(Arrows, "move"),
                    KeyHint.Of("select", shortcuts["Tree.Open"]),
                    KeyHint.Of("menu", shortcuts["Tree.Menu"])
                },
                TreeHintMode.Menu => new[] { new KeyHint(Escape, "close") },
                TreeHintMode.Grab => new[]
                {
                    new KeyHint(new[] { Click, Enter }, "place"),
                    new KeyHint(new[] { RightClick, Escape }, "cancel"),
                    new KeyHint(Arrows, "valid places"),
                    KeyHint.Of("open entry", shortcuts["Tree.Expand"])
                },
                _ => new[]
                {
                    new KeyHint(Arrows, "move"),
                    KeyHint.Of("select", shortcuts["Tree.Open"]),
                    KeyHint.Of("open", shortcuts["Tree.Expand"]),
                    KeyHint.Of("menu", shortcuts["Tree.Menu"]),
                    KeyHint.Of("add", shortcuts["List.Add"]),
                    KeyHint.Of("inspect", shortcuts["Tree.Inspect"]),
                    KeyHint.Of("undo", shortcuts["Edit.Undo"])
                }
            };

            return hints.OfType<KeyHint>().ToList();
        }
    }
}
