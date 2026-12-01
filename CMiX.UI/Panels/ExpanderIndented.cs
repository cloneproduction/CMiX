// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.LogicalTree;
using Avalonia.Media;

namespace CMiX.UI.Panels
{
    public class ExpanderIndented : Expander
    {
        static ExpanderIndented()
        {
            // A panel is open when it appears. The user closes what is not needed.
            IsExpandedProperty.OverrideDefaultValue<ExpanderIndented>(true);
            TogglesProperty.Changed.AddClassHandler<ExpanderIndented>((expander, e) => expander.ReplaceLogicalChild(e));
            IconContentProperty.Changed.AddClassHandler<ExpanderIndented>((expander, e) => expander.ReplaceLogicalChild(e));
        }

        // The control in the icon cell of the header, after the chevron, where a card has its kind icon. It is a logical child of the expander, so it takes its DataContext.
        public static readonly StyledProperty<object?> IconContentProperty =
            AvaloniaProperty.Register<ExpanderIndented, object?>(nameof(IconContent));
        public object? IconContent
        {
            get => GetValue(IconContentProperty);
            set => SetValue(IconContentProperty, value);
        }

        // The controls at the right end of the header. The toggles are a logical child of the expander, so they take its DataContext.
        public static readonly StyledProperty<object?> TogglesProperty =
            AvaloniaProperty.Register<ExpanderIndented, object?>(nameof(Toggles));
        public object? Toggles
        {
            get => GetValue(TogglesProperty);
            set => SetValue(TogglesProperty, value);
        }

        private void ReplaceLogicalChild(AvaloniaPropertyChangedEventArgs e)
        {
            if (e.OldValue is ILogical old)
                LogicalChildren.Remove(old);

            if (e.NewValue is ILogical child)
                LogicalChildren.Add(child);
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

        // The colour of the icon of the group.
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
