// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Popups;
using CMiX.UI.VisualTree;

namespace CMiX.UI.Controls.Toggles
{
    public partial class ToggleButtonPopup : UserControl, ICaptioned
    {
        public ToggleButtonPopup()
        {
            InitializeComponent();
        }

        public static readonly StyledProperty<Control?> PopupContentProperty =
            LogicalPanelContent.Register<ToggleButtonPopup>(nameof(PopupContent));
        public Control? PopupContent
        {
            get => GetValue(PopupContentProperty);
            set => SetValue(PopupContentProperty, value);
        }

        public static readonly StyledProperty<string> CaptionProperty =
            AvaloniaProperty.Register<ToggleButtonPopup, string>(nameof(Caption), string.Empty);
        public string Caption
        {
            get => GetValue(CaptionProperty);
            set => SetValue(CaptionProperty, value);
        }

        // The kind icon after the plus of ToggleButtonPopupSurface. Null shows no kind icon.
        public static readonly StyledProperty<string?> IconKeyProperty =
            AvaloniaProperty.Register<ToggleButtonPopup, string?>(nameof(IconKey));
        public string? IconKey
        {
            get => GetValue(IconKeyProperty);
            set => SetValue(IconKeyProperty, value);
        }

        public static readonly StyledProperty<IBrush?> IconBrushProperty =
            AvaloniaProperty.Register<ToggleButtonPopup, IBrush?>(nameof(IconBrush));
        public IBrush? IconBrush
        {
            get => GetValue(IconBrushProperty);
            set => SetValue(IconBrushProperty, value);
        }

        // The theme of the toggle. Null keeps the default theme of a ToggleButton.
        public static readonly StyledProperty<ControlTheme?> ToggleThemeProperty =
            AvaloniaProperty.Register<ToggleButtonPopup, ControlTheme?>(nameof(ToggleTheme));

        public ControlTheme? ToggleTheme
        {
            get => GetValue(ToggleThemeProperty);
            set => SetValue(ToggleThemeProperty, value);
        }

        // False: the popup stays open when the pointer goes away (see TogglePopup.ClosesOnPointerAway).
        public static readonly StyledProperty<bool> ClosesOnPointerAwayProperty =
            AvaloniaProperty.Register<ToggleButtonPopup, bool>(nameof(ClosesOnPointerAway), true);

        public bool ClosesOnPointerAway
        {
            get => GetValue(ClosesOnPointerAwayProperty);
            set => SetValue(ClosesOnPointerAwayProperty, value);
        }

        // The distance of the pointer from the popup and the toggle, in pixels, that closes the popup.
        public static readonly StyledProperty<double> PointerAwayDistanceProperty =
            AvaloniaProperty.Register<ToggleButtonPopup, double>(nameof(PointerAwayDistance), PointerAwayCloser.DefaultDistance);

        public double PointerAwayDistance
        {
            get => GetValue(PointerAwayDistanceProperty);
            set => SetValue(PointerAwayDistanceProperty, value);
        }

        public void Open() => popupToggle.IsChecked = true;
    }
}
