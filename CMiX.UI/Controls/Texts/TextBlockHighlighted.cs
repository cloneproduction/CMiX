// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using CMiX.UI.Search;

namespace CMiX.UI.Controls.Texts;

// A TextBlock that draws the letters of HighlightText in its text in AccentHoverBrush.
public class TextBlockHighlighted : TextBlock
{
    private const string HighlightBrushKey = "AccentHoverBrush";

    public static readonly StyledProperty<string?> HighlightTextProperty =
        AvaloniaProperty.Register<TextBlockHighlighted, string?>(nameof(HighlightText));

    public string? HighlightText
    {
        get => GetValue(HighlightTextProperty);
        set => SetValue(HighlightTextProperty, value);
    }

    // The styles of the TextBlock apply to this control as well.
    protected override Type StyleKeyOverride => typeof(TextBlock);

    // The run of the highlighted letters, or null when no letter is highlighted. For the tests.
    internal Run? HighlightRun { get; private set; }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == TextProperty || change.Property == HighlightTextProperty)
            ShowHighlight();
    }

    // A new collection each time: an Add to the collection of the TextBlock moves its Text into a run and empties the Text.
    private void ShowHighlight()
    {
        var match = SearchRules.MatchIn(HighlightText, Text);
        if (!match.IsFound)
        {
            ClearHighlight();
            return;
        }

        var text = Text!;
        HighlightRun = CreateHighlightRun(text.Substring(match.Start, match.Length));
        Inlines =
        [
            new Run(text.Substring(0, match.Start)),
            HighlightRun,
            new Run(text.Substring(match.Start + match.Length)),
        ];
    }

    private void ClearHighlight()
    {
        if (HighlightRun is null)
            return;

        HighlightRun = null;
        Inlines = [];
    }

    private Run CreateHighlightRun(string letters)
    {
        var run = new Run(letters);
        run.Bind(TextElement.ForegroundProperty, run.GetResourceObservable(HighlightBrushKey));
        return run;
    }
}
