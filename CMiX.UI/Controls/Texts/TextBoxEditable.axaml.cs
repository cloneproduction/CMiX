// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.UI.KeyHints;
using CMiX.UI.Menus;
using CMiX.UI.Modes;
using CMiX.UI.Values;
using CMiX.UI.VisualTree;

namespace CMiX.UI.Controls.Texts;

public partial class TextBoxEditable : UserControl, IModeTemporary
{
    public static readonly StyledProperty<bool> IsEditingProperty =
        AvaloniaProperty.Register<TextBoxEditable, bool>(nameof(IsEditing));
    public bool IsEditing
    {
        get => GetValue(IsEditingProperty);
        set => SetValue(IsEditingProperty, value);
    }

    public static readonly StyledProperty<string> TextProperty =
        AvaloniaProperty.Register<TextBoxEditable, string>(nameof(Text), defaultBindingMode: BindingMode.TwoWay);
    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    // What the box shows when it differs from Text, as a translated name. Null shows Text. A commit writes only a text that the user changed.
    public static readonly StyledProperty<string?> ShownTextProperty =
        AvaloniaProperty.Register<TextBoxEditable, string?>(nameof(ShownText));
    public string? ShownText
    {
        get => GetValue(ShownTextProperty);
        set => SetValue(ShownTextProperty, value);
    }

    public static readonly StyledProperty<object?> SuffixProperty =
        AvaloniaProperty.Register<TextBoxEditable, object?>(nameof(Suffix));
    public object? Suffix
    {
        get => GetValue(SuffixProperty);
        set => SetValue(SuffixProperty, value);
    }

    // The letters of the shown text that TextBlockHighlighted draws in the highlight, such as a search text. The input does not show it.
    public static readonly StyledProperty<string?> HighlightTextProperty =
        TextBlockHighlighted.HighlightTextProperty.AddOwner<TextBoxEditable>();
    public string? HighlightText
    {
        get => GetValue(HighlightTextProperty);
        set => SetValue(HighlightTextProperty, value);
    }

    // A read only box shows the text and never starts an edit: the name of a group or the title of a card.
    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        AvaloniaProperty.Register<TextBoxEditable, bool>(nameof(IsReadOnly));
    public bool IsReadOnly
    {
        get => GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    // How the shown text ends when it does not fit in the box. None, the default, cuts it at the edge. The input does not trim.
    public static readonly StyledProperty<TextTrimming> TextTrimmingProperty =
        TextBlock.TextTrimmingProperty.AddOwner<TextBoxEditable>();
    public TextTrimming TextTrimming
    {
        get => GetValue(TextTrimmingProperty);
        set => SetValue(TextTrimmingProperty, value);
    }

    // The hints of an edit. The edit box holds the footer while it edits.
    public static readonly IReadOnlyList<KeyHint> EditingHints =
    [
        new KeyHint(ValueKeyHints.Enter, "confirm"),
        ValueKeyHints.Cancel,
    ];

    private TopLevel? _topLevel;
    private readonly ContextMenuGuard _contextMenuGuard;
    private readonly TextEdit _edit;

    static TextBoxEditable()
    {
        TextEdit.EndedEvent.AddClassHandler<TextBoxEditable>((textbox, _) => textbox.SetCurrentValue(IsEditingProperty, false));

        IsEditingProperty.Changed.AddClassHandler<TextBoxEditable>((textbox, e) =>
        {
            if (!e.GetNewValue<bool>())
            {
                textbox.OnEditEnded();
                return;
            }

            if (textbox.IsReadOnly)
            {
                textbox.SetCurrentValue(IsEditingProperty, false);
                return;
            }

            textbox.OnSwitchToEditingMode();
        });

        TextProperty.Changed.AddClassHandler<TextBoxEditable>((textbox, _) => textbox.UpdateTextDisplay());
        ShownTextProperty.Changed.AddClassHandler<TextBoxEditable>((textbox, _) => textbox.UpdateTextDisplay());
        TextTrimmingProperty.Changed.AddClassHandler<TextBoxEditable>((textbox, _) => textbox.UpdateTextColumn());
    }

    public TextBoxEditable()
    {
        InitializeComponent();
        SetInputVisible(false);
        // The menu of an entry must not open in the edit mode.
        _contextMenuGuard = ContextMenuGuard.InstallWithEditMode(this, () => IsEditing);
        _edit = TextEdit.Of(inputValue);
        KeyHintSource.SetHints(inputValue, EditingHints);
        DoubleTapped += TextBoxEditable_DoubleTapped;
        AddHandler(PointerPressedEvent, TextBoxEditable_PointerPressed, RoutingStrategies.Tunnel);
    }

    private void UpdateTextDisplay() => textDisplay.Text = ShownText ?? Text;

    // A text can only trim in a column that is not wider than the box: a star column. An auto column is as wide as its text.
    private void UpdateTextColumn()
    {
        var width = GridLength.Star;
        if (TextTrimming == TextTrimming.None)
            width = GridLength.Auto;

        displayRow.ColumnDefinitions[0].Width = width;
    }

    private void SetInputVisible(bool editing)
    {
        inputValue.IsVisible = editing;
        textDisplay.IsVisible = !editing;
        displayRow.IsVisible = !editing;
    }

    private void TextBoxEditable_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        var item = this.FindAncestorOfType<ListBoxItem>();
        if (item is not null)
            item.IsSelected = true;
    }

    // Only a double tap on the text starts the edit mode. A double tap on the rest of the entry is for the entry.
    // A double tap on the text, or in the input while it is edited
    // (to select a word), is taken here, so the entry does not see it.
    private void TextBoxEditable_DoubleTapped(object? sender, TappedEventArgs e)
    {
        if (IsReadOnly)
            return;

        if (e.Source is Visual shown && VisualContainment.Contains(textDisplayBorder, shown))
        {
            SetCurrentValue(IsEditingProperty, true);
            e.Handled = true;
        }
        else if (e.Source is Visual source && VisualContainment.Contains(inputValue, source))
        {
            e.Handled = true;
        }
    }

    // The shown text. A double tap on it starts the edit mode.
    internal Control TextPart => textDisplayBorder;

    // True on the shown text and in the input of an edit, false on the rest of the box and on the suffix.
    public bool IsOnText(Visual source) =>
        VisualContainment.Contains(textDisplayBorder, source) || VisualContainment.Contains(inputValue, source);

    // The edit ends and the old text stays. TextEdit writes Text only on a commit.
    private void CancelEdit()
    {
        _edit.CancelMode();
        SetCurrentValue(IsEditingProperty, false);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        CancelEdit();
        base.OnDetachedFromVisualTree(e);
    }

    // True while a handler of the top level is hooked. For the tests.
    internal bool HasTopLevelHandlers => _topLevel is not null;

    bool IModeTemporary.IsInMode => IsEditing;

    void IModeTemporary.CommitMode() => OnSwitchToNormalMode();

    void IModeTemporary.CancelMode() => CancelEdit();

    private void OnSwitchToEditingMode()
    {
        SetInputVisible(true);
        HookTopLevelEvents();
        inputValue.Focus();
        inputValue.SelectAll();
    }

    // The edit ends with the text of the input. The converter of the input keeps the old text for an empty text.
    private void OnSwitchToNormalMode()
    {
        _edit.CommitMode();
        SetCurrentValue(IsEditingProperty, false);
    }

    // The input hides and the handlers go when IsEditing becomes false. An edit that ends from outside loses its typed text.
    private void OnEditEnded()
    {
        _edit.CancelMode();
        SetInputVisible(false);
        UnhookTopLevelEvents();
    }

    private void HookTopLevelEvents()
    {
        UnhookTopLevelEvents();
        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel is null)
            return;

        _topLevel.AddHandler(PointerWheelChangedEvent, ParentTopLevel_PointerWheelChanged, RoutingStrategies.Bubble, true);
        _topLevel.SizeChanged += ParentTopLevel_SizeChanged;
    }

    private void UnhookTopLevelEvents()
    {
        if (_topLevel is not null)
        {
            _topLevel.RemoveHandler(PointerWheelChangedEvent, ParentTopLevel_PointerWheelChanged);
            _topLevel.SizeChanged -= ParentTopLevel_SizeChanged;
            _topLevel = null;
        }
    }

    private void ParentTopLevel_PointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        OnSwitchToNormalMode();
    }

    private void ParentTopLevel_SizeChanged(object? sender, SizeChangedEventArgs e)
    {
        OnSwitchToNormalMode();
    }
}
