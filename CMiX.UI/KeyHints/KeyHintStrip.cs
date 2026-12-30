// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Layout;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Language;

namespace CMiX.UI.KeyHints;

// One quiet line: the title in capitals, then a short list of keys and what they do. Each key is in capitals, followed by its words
// in the muted brush. The keys of one hint are apart by a slash. The owner sets new content when its mode changes.
// The keys and the words follow the language. The title does not: it can be the name of an item.
// The parent sets the height, the padding and the background of the strip.
// The strip has no hit test and takes no focus, so a click goes through it. A hint that does not fit at the right is cut.
public class KeyHintStrip : Border
{
    // The slash between two keys of one hint.
    public const string KeySeparator = "/";

    // The context of the words of a hint in the table of words.
    public const string WordsContext = "KeyHint|";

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
        if (!string.IsNullOrEmpty(Content?.Title))
            line.Children.Add(new TextBlockShadowed { Text = UiText.ToUpper(Content.Title) });

        foreach (var hint in Content?.Hints ?? [])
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
                    item.Children.Add(Block(new TextBlockShadowed { Text = KeySeparator }, wordsBrush));

                item.Children.Add(Block(new TextBlockShadowed { [!TextBlock.TextProperty] = KeyBinding(hint.Keys[i]) }, keyBrush));
            }

            item.Children.Add(Block(new TextBlockShadowed { [!TextBlock.TextProperty] = UiText.Binding(WordsContext + hint.Words) }, wordsBrush));
            line.Children.Add(item);
        }
    }

    // The binding runs again when the language changes.
    private static Binding KeyBinding(string key)
    {
        var binding = UiText.TableBinding();
        binding.Converter = new FuncValueConverter<TextTable?, string>(_ => KeyText.CapitalsOf(key));
        return binding;
    }

    private static TextBlock Block(TextBlock block, string? brush)
    {
        if (brush is not null)
            block.Bind(TextBlock.ForegroundProperty, block.GetResourceObservable(brush));
        return block;
    }
}
