// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Media;

namespace CMiX.UI.Panels
{
    public class ExpanderIndented : Expander
    {
        static ExpanderIndented()
        {
            // A panel is open when it appears. The user closes what is not needed.
            IsExpandedProperty.OverrideDefaultValue<ExpanderIndented>(true);
        }

        public static readonly StyledProperty<int> IndentationProperty =
            AvaloniaProperty.Register<ExpanderIndented, int>(nameof(Indentation), 0, defaultBindingMode: BindingMode.TwoWay);
        public int Indentation
        {
            get => GetValue(IndentationProperty);
            set => SetValue(IndentationProperty, value);
        }

        public static readonly StyledProperty<string?> IconKeyProperty =
            AvaloniaProperty.Register<ExpanderIndented, string?>(nameof(IconKey));
        public string? IconKey
        {
            get => GetValue(IconKeyProperty);
            set => SetValue(IconKeyProperty, value);
        }

        // The colour of the icon and of the bar at the left of the group under the pointer.
        public static readonly StyledProperty<IBrush?> IconBrushProperty =
            AvaloniaProperty.Register<ExpanderIndented, IBrush?>(nameof(IconBrush));
        public IBrush? IconBrush
        {
            get => GetValue(IconBrushProperty);
            set => SetValue(IconBrushProperty, value);
        }

        // The text at the right of a closed header.
        public static readonly StyledProperty<string?> SummaryProperty =
            AvaloniaProperty.Register<ExpanderIndented, string?>(nameof(Summary));
        public string? Summary
        {
            get => GetValue(SummaryProperty);
            set => SetValue(SummaryProperty, value);
        }

        // The number at the bottom right of the icon. Zero shows no number.
        public static readonly StyledProperty<int> CountProperty =
            AvaloniaProperty.Register<ExpanderIndented, int>(nameof(Count));
        public int Count
        {
            get => GetValue(CountProperty);
            set => SetValue(CountProperty, value);
        }

        public static readonly DirectProperty<ExpanderIndented, Thickness> IndentationMarginProperty =
            AvaloniaProperty.RegisterDirect<ExpanderIndented, Thickness>(nameof(IndentationMargin), o => o.IndentationMargin);
        private Thickness _indentationMargin;
        public Thickness IndentationMargin
        {
            get => _indentationMargin;
            private set => SetAndRaise(IndentationMarginProperty, ref _indentationMargin, value);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IndentationProperty)
                IndentationMargin = new Thickness(Indentation, 0, 0, 0);
        }
    }
}
