// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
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

        // The modifiers that the user holds. A hint whose modifiers are all held shows in the active brush.
        public static readonly StyledProperty<KeyModifiers> HeldModifiersProperty =
            AvaloniaProperty.Register<KeyHintStrip, KeyModifiers>(nameof(HeldModifiers));

        public KeyModifiers HeldModifiers
        {
            get => GetValue(HeldModifiersProperty);
            set => SetValue(HeldModifiersProperty, value);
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
            if (change.Property == ContentProperty || change.Property == HeldModifiersProperty)
                ShowHints();
        }

        private bool IsHeld(KeyHint hint) => hint.Modifiers != KeyModifiers.None && (HeldModifiers & hint.Modifiers) == hint.Modifiers;

        private void ShowHints()
        {
            line.Children.Clear();
            if (!string.IsNullOrEmpty(Content?.Caption))
                line.Children.Add(new TextBlock { Text = Content.Caption.ToUpperInvariant() });

            foreach (var hint in Content?.Hints ?? Array.Empty<KeyHint>())
            {
                var item = new StackPanel { Orientation = Orientation.Horizontal };
                item.Bind(StackPanel.SpacingProperty, item.GetResourceObservable("SpacingSM"));
                // A key keeps the foreground of the strip. A hint of the held modifiers shows its keys and its words in the active brush.
                string? keyBrush = null;
                var wordsBrush = "TextMutedBrush";
                if (IsHeld(hint))
                {
                    keyBrush = "ActiveForegroundBrush";
                    wordsBrush = "ActiveForegroundBrush";
                }

                for (var i = 0; i < hint.Keys.Count; i++)
                {
                    if (i > 0)
                        item.Children.Add(Text(KeySeparator, wordsBrush));

                    item.Children.Add(Text(hint.Keys[i].ToUpperInvariant(), keyBrush));
                }

                item.Children.Add(Text(hint.Words, wordsBrush));
                line.Children.Add(item);
            }
        }

        private static TextBlock Text(string text, string? brush)
        {
            var block = new TextBlock { Text = text };
            if (brush != null)
                block.Bind(TextBlock.ForegroundProperty, block.GetResourceObservable(brush));
            return block;
        }
    }
}
