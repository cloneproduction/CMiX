// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using CMiX.UI.Controls.Pickers;
using Xunit;

namespace CMiX.UI.Tests.Controls.Pickers
{
    // Home and End highlight the first and the last usable entry, and stay with the caret of a text box.
    public class PickerKeysTests
    {
        private sealed class Entries : IPickerEntries
        {
            public bool[] Usable { get; init; } = { true, true, true, true };
            public int Count => Usable.Length;
            public int Highlighted { get; set; } = 1;
            public bool Searching => false;
            public bool IsUsable(int index) => Usable[index];
            public void Highlight(int index) => Highlighted = index;
            public bool TryActivate(int index) => true;
            public void ClearSearch() { }
        }

        private static KeyEventArgs Press(PickerKeys keys, Key key, object source)
        {
            var args = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, Source = source };
            keys.OnKeyDown(source, args);
            return args;
        }

        [AvaloniaFact]
        public void Press_HomeAndEnd_HighlightTheFirstAndTheLastEntry()
        {
            var entries = new Entries();
            var keys = new PickerKeys(entries);

            Assert.True(Press(keys, Key.End, new Border()).Handled);
            Assert.Equal(3, entries.Highlighted);

            Assert.True(Press(keys, Key.Home, new Border()).Handled);
            Assert.Equal(0, entries.Highlighted);
        }

        [AvaloniaFact]
        public void Press_HomeAndEnd_SkipAnEntryThatIsNotUsable()
        {
            var entries = new Entries { Usable = new[] { false, true, true, false } };
            var keys = new PickerKeys(entries);

            Press(keys, Key.End, new Border());
            Assert.Equal(2, entries.Highlighted);

            Press(keys, Key.Home, new Border());
            Assert.Equal(1, entries.Highlighted);
        }

        [AvaloniaFact]
        public void Press_HomeAndEndInATextBox_KeepTheHighlightForTheCaret()
        {
            var entries = new Entries();
            var keys = new PickerKeys(entries);

            Assert.False(Press(keys, Key.Home, new TextBox()).Handled);
            Assert.False(Press(keys, Key.End, new TextBox()).Handled);
            Assert.Equal(1, entries.Highlighted);
        }
    }
}
