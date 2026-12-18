// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using CMiX.UI.Converters;
using CMiX.UI.Menus;
using CMiX.UI.Modes;
using CMiX.UI.Values;

namespace CMiX.UI.Controls.Texts
{
    // Shows a key gesture and records the next key combination while it has the focus.
    public partial class TextBoxKeyGesture : UserControl, IValueText, IModeTemporary
    {
        public static readonly StyledProperty<KeyGesture?> GestureProperty =
            AvaloniaProperty.Register<TextBoxKeyGesture, KeyGesture?>(nameof(Gesture), defaultBindingMode: BindingMode.TwoWay);
        public KeyGesture? Gesture
        {
            get => GetValue(GestureProperty);
            set => SetValue(GestureProperty, value);
        }

        public static readonly StyledProperty<ICommand?> ResetCommandProperty =
            AvaloniaProperty.Register<TextBoxKeyGesture, ICommand?>(nameof(ResetCommand));
        public ICommand? ResetCommand
        {
            get => GetValue(ResetCommandProperty);
            set => SetValue(ResetCommandProperty, value);
        }

        // The text that shows while the box records.
        internal const string RecordingText = "Press keys";

        // The text that shows when there is no gesture.
        internal const string NoneText = "None";

        private PressEndsMode? _modePress;
        private KeyGesture? _gestureAtStart;

        public TextBoxKeyGesture()
        {
            InitializeComponent();
            ContextMenuGuard.InstallWithEditMode(this, () => IsFocused);
            ValueMenu.Follow(this, ResetCommandProperty);
            UpdateText();
        }

        // The text that shows now. For the tests.
        internal string? ShownText => gestureText.Text;

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == GestureProperty)
                UpdateText();
        }

        protected override void OnGotFocus(GotFocusEventArgs e)
        {
            base.OnGotFocus(e);
            _gestureAtStart = Gesture;
            _modePress?.Dispose();
            _modePress = PressEndsMode.Start(this, this);
            PseudoClasses.Set(":recording", true);
            UpdateText();
        }

        protected override void OnLostFocus(RoutedEventArgs e)
        {
            base.OnLostFocus(e);
            _modePress?.Dispose();
            _modePress = null;
            PseudoClasses.Set(":recording", false);
            UpdateText();
        }

        // A left click gives the focus. A right click opens the menu when the box does not record.
        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                return;

            Focus(NavigationMethod.Pointer);
            e.Handled = true;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (!IsFocused)
            {
                base.OnKeyDown(e);
                return;
            }

            e.Handled = true;

            if (IsModifierKey(e.Key))
                return;

            if (e.Key == Key.Escape)
            {
                LeaveFocus();
                return;
            }

            if (e.Key == Key.Back || e.Key == Key.Delete)
            {
                Gesture = null;
                return;
            }

            Gesture = new KeyGesture(e.Key, e.KeyModifiers);
            LeaveFocus();
        }

        private static bool IsModifierKey(Key key) => key is
            Key.LeftCtrl or Key.RightCtrl or
            Key.LeftShift or Key.RightShift or
            Key.LeftAlt or Key.RightAlt or
            Key.LWin or Key.RWin;

        bool IModeTemporary.IsInMode => IsFocused;

        void IModeTemporary.CommitMode() => LeaveFocus();

        void IModeTemporary.CancelMode()
        {
            Gesture = _gestureAtStart;
            LeaveFocus();
        }

        private void LeaveFocus()
        {
            TopLevel.GetTopLevel(this)?.FocusManager?.ClearFocus();
        }

        private void UpdateText()
        {
            gestureText.Text = IsFocused ? RecordingText : Gesture is { } gesture ? KeyGestureToTextConverter.TextOf(gesture) : NoneText;
        }

        bool IValueText.CanCopyValueText() => Gesture is not null;

        string IValueText.CopyValueText() => Gesture is { } gesture ? KeyGestureToTextConverter.TextOf(gesture) : string.Empty;

        bool IValueText.CanPasteValueText(string? text) => TryParse(text, out _);

        void IValueText.PasteValueText(string? text)
        {
            if (TryParse(text, out var gesture))
                Gesture = gesture;
        }

        private static bool TryParse(string? text, out KeyGesture? gesture)
        {
            gesture = null;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            try
            {
                gesture = KeyGestureToTextConverter.Parse(text.Trim());
                return gesture.Key != Key.None;
            }
            catch (Exception e) when (e is ArgumentException or FormatException)
            {
                return false;
            }
        }
    }
}
