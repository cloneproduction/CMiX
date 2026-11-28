// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Popups;

namespace CMiX.UI.Controls
{
    public partial class ButtonPopup : UserControl, ICaptioned
    {
        public ButtonPopup()
        {
            InitializeComponent();
        }

        public static readonly StyledProperty<Control?> PopupContentProperty =
            LogicalPanelContent.Register<ButtonPopup>(nameof(PopupContent));
        public Control? PopupContent
        {
            get => GetValue(PopupContentProperty);
            set => SetValue(PopupContentProperty, value);
        }

        public static readonly StyledProperty<string> CaptionProperty =
            AvaloniaProperty.Register<ButtonPopup, string>(nameof(Caption), string.Empty);
        public string Caption
        {
            get => GetValue(CaptionProperty);
            set => SetValue(CaptionProperty, value);
        }

        // The theme of the toggle. Null keeps the default theme of a ToggleButton.
        public static readonly StyledProperty<ControlTheme?> ToggleThemeProperty =
            AvaloniaProperty.Register<ButtonPopup, ControlTheme?>(nameof(ToggleTheme));

        public ControlTheme? ToggleTheme
        {
            get => GetValue(ToggleThemeProperty);
            set => SetValue(ToggleThemeProperty, value);
        }

        // False: the popup stays open when the pointer goes away (see TogglePopup.ClosesOnPointerAway).
        public static readonly StyledProperty<bool> ClosesOnPointerAwayProperty =
            AvaloniaProperty.Register<ButtonPopup, bool>(nameof(ClosesOnPointerAway), true);

        public bool ClosesOnPointerAway
        {
            get => GetValue(ClosesOnPointerAwayProperty);
            set => SetValue(ClosesOnPointerAwayProperty, value);
        }

        // The distance of the pointer from the popup and the toggle, in pixels, that closes the popup.
        public static readonly StyledProperty<double> PointerAwayDistanceProperty =
            AvaloniaProperty.Register<ButtonPopup, double>(nameof(PointerAwayDistance), PointerAwayCloser.DefaultDistance);

        public double PointerAwayDistance
        {
            get => GetValue(PointerAwayDistanceProperty);
            set => SetValue(PointerAwayDistanceProperty, value);
        }

        public void Open() => popupToggle.IsChecked = true;
    }
}
