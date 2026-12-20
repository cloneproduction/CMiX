// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Modes;
using CMiX.UI.Values;

namespace CMiX.UI.Controls.Number;

// The box of a value: TextEdit commits the typed text to Text, and Text gives the value when it is a number or an expression.
[TemplatePart("PART_TextBox", typeof(TextBox))]
public class NumericInput : TemplatedControl, IModeTemporary
{
    private TextBox? _textBox;
    private TextEdit? _edit;

    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<NumericInput, double>(nameof(Value), 0.0, defaultBindingMode: BindingMode.TwoWay);
    public double Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public static readonly StyledProperty<bool> IsEditingProperty =
        AvaloniaProperty.Register<NumericInput, bool>(nameof(IsEditing), false, defaultBindingMode: BindingMode.TwoWay);
    public bool IsEditing
    {
        get => GetValue(IsEditingProperty);
        set => SetValue(IsEditingProperty, value);
    }

    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<NumericInput, double>(nameof(Minimum), double.MinValue);
    public double Minimum
    {
        get => GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<NumericInput, double>(nameof(Maximum), double.MaxValue);
    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public static readonly StyledProperty<bool> IsIntegerProperty =
        AvaloniaProperty.Register<NumericInput, bool>(nameof(IsInteger));
    public bool IsInteger
    {
        get => GetValue(IsIntegerProperty);
        set => SetValue(IsIntegerProperty, value);
    }

    // The text of the box. TextEdit writes the typed text here on a commit.
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<NumericInput, string?>(nameof(Text), defaultBindingMode: BindingMode.TwoWay);
    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    // The control that holds the box puts the typed text where it shows its value.
    public static readonly StyledProperty<TextAlignment> TextAlignmentProperty =
        TextBox.TextAlignmentProperty.AddOwner<NumericInput>();
    public TextAlignment TextAlignment
    {
        get => GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    // The parts beside the text, as in a TextBox. A DragValue keeps the room of its sub and add buttons here.
    public static readonly StyledProperty<object?> InnerLeftContentProperty =
        TextBox.InnerLeftContentProperty.AddOwner<NumericInput>();
    public object? InnerLeftContent
    {
        get => GetValue(InnerLeftContentProperty);
        set => SetValue(InnerLeftContentProperty, value);
    }

    public static readonly StyledProperty<object?> InnerRightContentProperty =
        TextBox.InnerRightContentProperty.AddOwner<NumericInput>();
    public object? InnerRightContent
    {
        get => GetValue(InnerRightContentProperty);
        set => SetValue(InnerRightContentProperty, value);
    }

    // A commit of a text that is not a number and not an expression raises it. The value does not change.
    public static readonly RoutedEvent<EvaluationFailedEventArgs> EvaluationFailedEvent =
        RoutedEvent.Register<NumericInput, EvaluationFailedEventArgs>(nameof(EvaluationFailed), RoutingStrategies.Bubble);

    public event EventHandler<EvaluationFailedEventArgs>? EvaluationFailed
    {
        add => AddHandler(EvaluationFailedEvent, value);
        remove => RemoveHandler(EvaluationFailedEvent, value);
    }

    static NumericInput()
    {
        IsEditingProperty.Changed.AddClassHandler<NumericInput>(OnIsEditingChanged);
        TextProperty.Changed.AddClassHandler<NumericInput>((input, _) => input.OnTextChanged());
        TextEdit.EndedEvent.AddClassHandler<NumericInput>((input, _) => input.SetCurrentValue(IsEditingProperty, false));
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_textBox is not null)
        {
            _textBox.KeyDown -= TextBox_KeyDown;
            _textBox.RemoveHandler(PointerPressedEvent, TextBox_PointerPressing);
        }

        _textBox = e.NameScope.Find<TextBox>("PART_TextBox");
        _edit = null;
        if (_textBox is not null)
        {
            _edit = TextEdit.Of(_textBox);
            _textBox.KeyDown += TextBox_KeyDown;
            _textBox.AddHandler(PointerPressedEvent, TextBox_PointerPressing, RoutingStrategies.Tunnel);
        }
    }

    private static void OnIsEditingChanged(NumericInput control, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.GetNewValue<bool>())
            control.EnterEditMode();
        else
            control.ExitEditMode();
    }

    // As in Blender, the second press of a double click in a box with a selection places the cursor.
    // The press is handled here, so the TextBox does not select a word and does not extend the selection on a drag.
    private void TextBox_PointerPressing(object? sender, PointerPressedEventArgs e)
    {
        if (_textBox is null || !PlacesTheCursor(_textBox, e))
            return;

        var presenter = _textBox.GetVisualDescendants().OfType<TextPresenter>().FirstOrDefault();
        if (presenter is null)
            return;

        presenter.MoveCaretToPoint(e.GetPosition(presenter));
        var index = presenter.CaretIndex;
        _textBox.SetCurrentValue(TextBox.SelectionStartProperty, index);
        _textBox.SetCurrentValue(TextBox.SelectionEndProperty, index);
        e.Handled = true;
    }

    // A second left press with no Shift, in a box with a selection.
    private static bool PlacesTheCursor(TextBox box, PointerPressedEventArgs e)
    {
        if (e.ClickCount < 2 || e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            return false;
        if (!e.GetCurrentPoint(box).Properties.IsLeftButtonPressed)
            return false;
        return box.SelectionStart != box.SelectionEnd;
    }

    private void EnterEditMode()
    {
        // The theme keeps the control hidden through IsVisible until editing starts,
        // and Avalonia never measures an invisible control, so the template is not
        // applied yet on the first edit. Become visible first and force the template
        // so PART_TextBox exists. The control overlaps the value display in the same
        // grid cell, so toggling IsVisible causes no layout shift.
        IsVisible = true;
        ApplyTemplate();
        if (_textBox is null)
            return;

        if (IsInteger)
            SetCurrentValue(TextProperty, ValueText.FormatDisplayInteger(Value));
        else
            SetCurrentValue(TextProperty, ValueText.FormatDisplay(Value));
        Dispatcher.UIThread.Post(() =>
        {
            _textBox.Focus();
            _textBox.SelectAll();
        }, DispatcherPriority.Loaded);
    }

    // An edit that ends from outside, for example when IsEditing is set to false, loses its typed text.
    private void ExitEditMode()
    {
        IsVisible = false;
        _edit?.CancelMode();
    }

    // Only a commit of the edit changes Value. An empty text keeps the value.
    // A text that is not a number or an expression keeps the value and raises EvaluationFailed.
    private void OnTextChanged()
    {
        if (_edit is not { IsInMode: true })
            return;
        if (string.IsNullOrWhiteSpace(Text))
            return;

        if (!ValueText.TryParse(Text, out double result) && !ValueExpression.TryEvaluate(Text, out result, out string error))
        {
            RaiseEvent(new EvaluationFailedEventArgs(EvaluationFailedEvent, error));
            return;
        }

        if (IsInteger)
            result = NumberRules.ToInteger(result);
        SetCurrentValue(ValueProperty, Math.Clamp(result, Minimum, Maximum));
    }

    public void Commit()
    {
        _edit?.CommitMode();
        SetCurrentValue(IsEditingProperty, false);
    }

    // The typed text goes. Value changes only on a commit, so nothing is restored.
    private void Cancel()
    {
        _edit?.CancelMode();
        SetCurrentValue(IsEditingProperty, false);
    }

    bool IModeTemporary.IsInMode => IsEditing;

    void IModeTemporary.CommitMode() => Commit();

    void IModeTemporary.CancelMode() => Cancel();

    private void TextBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Tab)
            CommitAndEditNext(e);
    }

    // Tab commits the value and edits the next editor. Shift+Tab edits the previous one.
    private void CommitAndEditNext(KeyEventArgs e)
    {
        e.Handled = true;
        IEditableValue? next;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            next = EditCycle.FindPrevious(this);
        else
            next = EditCycle.FindNext(this);
        Commit();
        if (next is null)
            return;

        next.IsEditing = true;
        (next as Control)?.BringIntoView();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (IsEditing)
            Cancel();
        base.OnDetachedFromVisualTree(e);
    }
}
