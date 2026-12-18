// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace CMiX.UI.KeyHints
{
    // One quiet line: the caption in capitals, then a short list of keys and what they do. Each key is in capitals, followed by its words
    // in the muted brush. The keys of one hint are apart by a slash. The text is static: the owner sets new content when its mode changes.
    // The parent sets the height, the padding and the background of the strip.
    // The strip has no hit test and takes no focus, so a click goes through it. A hint that does not fit at the right is cut.
    public class KeyHintStrip : Border
    {
        // The slash between two keys of one hint.
        public const string KeySeparator = "/";

        public static readonly StyledProperty<KeyHintContent?> ContentProperty =
            AvaloniaProperty.Register<KeyHintStrip, KeyHintContent?>(nameof(Content));

        public KeyHintContent? Content
        {
            get => GetValue(ContentProperty);
            set => SetValue(ContentProperty, value);
        }

        private readonly StackPanel line = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

        public KeyHintStrip()
        {
            Focusable = false;
            IsHitTestVisible = false;
            ClipToBounds = true;
            line.Bind(StackPanel.SpacingProperty, line.GetResourceObservable("SpacingLG"));
            Child = line;
        }

        protected override Type StyleKeyOverride => typeof(Border);

        // The line of the hints. A test reads it.
        internal StackPanel Line => line;

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == ContentProperty)
                ShowHints();
        }

        private void ShowHints()
        {
            line.Children.Clear();
            if (!string.IsNullOrEmpty(Content?.Caption))
                line.Children.Add(new TextBlock { Text = Content.Caption.ToUpperInvariant() });

            foreach (var hint in Content?.Hints ?? Array.Empty<KeyHint>())
            {
                var item = new StackPanel { Orientation = Orientation.Horizontal };
                item.Bind(StackPanel.SpacingProperty, item.GetResourceObservable("SpacingSM"));
                for (var i = 0; i < hint.Keys.Count; i++)
                {
                    if (i > 0)
                        item.Children.Add(Words(KeySeparator));

                    item.Children.Add(new TextBlock { Text = hint.Keys[i].ToUpperInvariant() });
                }

                item.Children.Add(Words(hint.Words));
                line.Children.Add(item);
            }
        }

        private static TextBlock Words(string text)
        {
            var words = new TextBlock { Text = text };
            words.Bind(TextBlock.ForegroundProperty, words.GetResourceObservable("TextMutedBrush"));
            return words;
        }
    }
}
