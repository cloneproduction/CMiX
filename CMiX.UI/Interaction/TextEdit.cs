// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace CMiX.UI.Interaction
{
    // The typed text of a TextBox goes to Text only on a commit: Enter, a left press outside, Tab or a loss of focus.
    // Escape or a right press anywhere puts back the old text. The box raises Ended after a commit or a cancel.
    public sealed class TextEdit : IModeTemporary
    {
        public static readonly AttachedProperty<string?> TextProperty =
            AvaloniaProperty.RegisterAttached<TextEdit, TextBox, string?>("Text", defaultBindingMode: BindingMode.TwoWay);

        public static readonly RoutedEvent<RoutedEventArgs> EndedEvent =
            RoutedEvent.Register<TextEdit, RoutedEventArgs>("Ended", RoutingStrategies.Bubble);

        private static readonly AttachedProperty<TextEdit?> EditProperty =
            AvaloniaProperty.RegisterAttached<TextEdit, TextBox, TextEdit?>("Edit");

        private readonly TextBox _box;
        private PressEndsMode? _press;
        private string? _startText;
        private bool _isEditing;

        static TextEdit()
        {
            TextProperty.Changed.AddClassHandler<TextBox>(OnTextChanged);
        }

        private TextEdit(TextBox box)
        {
            _box = box;
        }

        public static string? GetText(TextBox box) => box.GetValue(TextProperty);

        public static void SetText(TextBox box, string? value) => box.SetValue(TextProperty, value);

        // True when TextEdit holds the text of the box.
        internal static bool IsSetOn(TextBox box) => box.GetValue(EditProperty) != null;

        // The edit of the box. Makes it when the box has none yet.
        internal static TextEdit Of(TextBox box)
        {
            var edit = box.GetValue(EditProperty);
            if (edit == null)
            {
                edit = new TextEdit(box);
                box.SetValue(EditProperty, edit);
                edit.Hook();
            }

            return edit;
        }

        public bool IsInMode => _isEditing;

        public void CommitMode()
        {
            if (!_isEditing)
                return;

            Commit();
            Leave();
        }

        public void CancelMode()
        {
            if (!_isEditing)
                return;

            Cancel();
            Leave();
        }

        private static void OnTextChanged(TextBox box, AvaloniaPropertyChangedEventArgs e)
        {
            var edit = Of(box);
            if (!edit._isEditing)
                edit.Show();
        }

        private void Hook()
        {
            _box.GotFocus += OnGotFocus;
            _box.LostFocus += OnLostFocus;
            _box.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
            _box.DetachedFromVisualTree += OnDetached;
        }

        private void OnGotFocus(object? sender, GotFocusEventArgs e)
        {
            if (!ReferenceEquals(e.Source, _box) || _isEditing)
                return;

            _startText = _box.Text;
            _isEditing = true;
            _press?.Dispose();
            _press = PressEndsMode.Start(_box, this);
        }

        private void OnLostFocus(object? sender, RoutedEventArgs e)
        {
            if (ReferenceEquals(e.Source, _box))
                Commit();
        }

        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (!_isEditing)
                return;

            if (e.Key == Key.Enter)
            {
                CommitMode();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                CancelMode();
                e.Handled = true;
            }
        }

        // A box that leaves the window ends its edit, so its press rule does not stay on the window.
        private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e) => Cancel();

        // The binding writes the text to its source. The box then shows the value of the source, also when the converter rejects the text.
        private void Commit()
        {
            if (!_isEditing)
                return;

            _box.SetCurrentValue(TextProperty, _box.Text);
            End();
            BindingOperations.GetBindingExpressionBase(_box, TextProperty)?.UpdateTarget();
            Show();
            RaiseEnded();
        }

        private void Cancel()
        {
            if (!_isEditing)
                return;

            _box.Text = _startText;
            End();
            RaiseEnded();
        }

        private void RaiseEnded() => _box.RaiseEvent(new RoutedEventArgs(EndedEvent, _box));

        private void End()
        {
            _isEditing = false;
            _press?.Dispose();
            _press = null;
        }

        private void Show() => _box.Text = GetText(_box);

        private void Leave() => TopLevel.GetTopLevel(_box)?.FocusManager?.ClearFocus();
    }
}
