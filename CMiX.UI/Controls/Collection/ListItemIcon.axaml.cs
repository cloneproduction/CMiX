// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Media;

namespace CMiX.UI.Controls.Collection
{
    // A row of a list: an icon, a name that can be edited, and a toggle on the right (an eye).
    // The application sets the properties. The row knows nothing about the model.
    public partial class ListItemIcon : UserControl
    {
        static ListItemIcon()
        {
            IconBrushProperty.Changed.AddClassHandler<ListItemIcon>((item, _) => item.UpdatePseudoClasses());
            IsCheckedProperty.Changed.AddClassHandler<ListItemIcon>((item, _) => item.UpdatePseudoClasses());
        }

        public ListItemIcon()
        {
            InitializeComponent();
        }

        private void UpdatePseudoClasses()
        {
            PseudoClasses.Set(":kind", IconBrush != null);
            PseudoClasses.Set(":hidden", IsChecked);
        }

        public static readonly StyledProperty<string> IconProperty =
            AvaloniaProperty.Register<ListItemIcon, string>(nameof(Icon));

        // The key of the icon, see Icons.
        public string Icon
        {
            get => GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }

        public static readonly StyledProperty<string?> TitleProperty =
            AvaloniaProperty.Register<ListItemIcon, string?>(nameof(Title), defaultBindingMode: BindingMode.TwoWay);

        public string? Title
        {
            get => GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        public static readonly StyledProperty<bool> IsCheckedProperty =
            AvaloniaProperty.Register<ListItemIcon, bool>(nameof(IsChecked), false, defaultBindingMode: BindingMode.TwoWay);

        // The toggle on the right. The default theme shows an eye.
        public bool IsChecked
        {
            get => GetValue(IsCheckedProperty);
            set => SetValue(IsCheckedProperty, value);
        }

        public static readonly StyledProperty<IBrush?> IconBrushProperty =
            AvaloniaProperty.Register<ListItemIcon, IBrush?>(nameof(IconBrush));

        // The kind colour of the icon. By default the ItemBorderBrush of the ListBoxCMiX. Null keeps the grey icon.
        public IBrush? IconBrush
        {
            get => GetValue(IconBrushProperty);
            set => SetValue(IconBrushProperty, value);
        }

        public static readonly StyledProperty<IBrush?> IconForegroundProperty =
            AvaloniaProperty.Register<ListItemIcon, IBrush?>(nameof(IconForeground));

        // The colour that the icon shows. The styles of ListItemIcon set it from the state of the item.
        public IBrush? IconForeground
        {
            get => GetValue(IconForegroundProperty);
            set => SetValue(IconForegroundProperty, value);
        }

        public static readonly StyledProperty<double> IconOpacityProperty =
            AvaloniaProperty.Register<ListItemIcon, double>(nameof(IconOpacity), 1);

        // The opacity of the icon. The styles of ListItemIcon set it from the state of the item.
        public double IconOpacity
        {
            get => GetValue(IconOpacityProperty);
            set => SetValue(IconOpacityProperty, value);
        }
    }
}
