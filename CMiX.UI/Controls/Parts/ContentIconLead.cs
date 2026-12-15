// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace CMiX.UI.Controls.Parts
{
    // An icon at the left end, then the content centered in the rest. A toggle shows IconKeyChecked while it is on.
    public class ContentIconLead : ContentControl
    {
        public static readonly AttachedProperty<string?> IconKeyProperty =
            AvaloniaProperty.RegisterAttached<ContentIconLead, Control, string?>("IconKey");

        public static string? GetIconKey(Control control) => control.GetValue(IconKeyProperty);

        public static void SetIconKey(Control control, string? value) => control.SetValue(IconKeyProperty, value);

        public string? IconKey
        {
            get => GetValue(IconKeyProperty);
            set => SetValue(IconKeyProperty, value);
        }

        public static readonly AttachedProperty<string?> IconKeyCheckedProperty =
            AvaloniaProperty.RegisterAttached<ContentIconLead, Control, string?>("IconKeyChecked");

        public static string? GetIconKeyChecked(Control control) => control.GetValue(IconKeyCheckedProperty);

        public static void SetIconKeyChecked(Control control, string? value) => control.SetValue(IconKeyCheckedProperty, value);

        public string? IconKeyChecked
        {
            get => GetValue(IconKeyCheckedProperty);
            set => SetValue(IconKeyCheckedProperty, value);
        }

        public static readonly StyledProperty<bool> IsCheckedProperty =
            AvaloniaProperty.Register<ContentIconLead, bool>(nameof(IsChecked));

        public bool IsChecked
        {
            get => GetValue(IsCheckedProperty);
            set => SetValue(IsCheckedProperty, value);
        }

        public static readonly StyledProperty<double> IconOpacityProperty =
            AvaloniaProperty.Register<ContentIconLead, double>(nameof(IconOpacity), 1d);

        public double IconOpacity
        {
            get => GetValue(IconOpacityProperty);
            set => SetValue(IconOpacityProperty, value);
        }

        private AppIcon? icon;

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            icon = e.NameScope.Find<AppIcon>("PART_Icon");
            ShowIcon();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IconKeyProperty || change.Property == IconKeyCheckedProperty || change.Property == IsCheckedProperty)
            {
                ShowIcon();
            }
        }

        // Sets the shown key on the icon. The icon hides when the key is empty, so it takes no space and no gap.
        private void ShowIcon()
        {
            if (icon == null)
            {
                return;
            }
            var key = IconKey;
            if (IsChecked && !string.IsNullOrEmpty(IconKeyChecked))
            {
                key = IconKeyChecked;
            }
            icon.IconKey = key;
            icon.IsVisible = !string.IsNullOrEmpty(key);
        }
    }
}
