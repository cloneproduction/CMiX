// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.LogicalTree;
using Avalonia.Media;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.String;
using CMiX.UI.VisualTree;

namespace CMiX.UI.Rows
{
    // The content of a one line item: the chevron cell, the kind icon, the name with its suffix and the toggles at the right end.
    // A row of the tree, the title of the inspector, a composable row and the header of a card draw it. The host draws the surface around it.
    public class RowContent : TemplatedControl
    {
        private Control? _icons;
        private Control? _disclosure;
        private Chevron? _chevron;
        private Control? _kindIcon;
        private TextBoxEditable? _name;
        private Control? _toggles;

        public static readonly StyledProperty<string?> IconKeyProperty =
            AvaloniaProperty.Register<RowContent, string?>(nameof(IconKey));

        public static readonly StyledProperty<IBrush?> IconBrushProperty =
            AvaloniaProperty.Register<RowContent, IBrush?>(nameof(IconBrush));

        public static readonly StyledProperty<string?> TextProperty =
            AvaloniaProperty.Register<RowContent, string?>(nameof(Text), defaultBindingMode: BindingMode.TwoWay);

        public static readonly StyledProperty<bool> IsReadOnlyProperty =
            AvaloniaProperty.Register<RowContent, bool>(nameof(IsReadOnly));

        public static readonly StyledProperty<string?> HighlightTextProperty =
            AvaloniaProperty.Register<RowContent, string?>(nameof(HighlightText));

        // A row of a tree has the cell also when it can not open, so the icons of all rows line up.
        public static readonly StyledProperty<bool> HasDisclosureCellProperty =
            AvaloniaProperty.Register<RowContent, bool>(nameof(HasDisclosureCell));

        public static readonly StyledProperty<bool> CanOpenProperty =
            AvaloniaProperty.Register<RowContent, bool>(nameof(CanOpen));

        public static readonly StyledProperty<bool> IsOpenProperty =
            AvaloniaProperty.Register<RowContent, bool>(nameof(IsOpen), defaultBindingMode: BindingMode.TwoWay);

        public static readonly StyledProperty<object?> SuffixProperty =
            AvaloniaProperty.Register<RowContent, object?>(nameof(Suffix));

        public static readonly StyledProperty<object?> TogglesProperty =
            AvaloniaProperty.Register<RowContent, object?>(nameof(Toggles));

        // A suffix or toggles control is a logical child of the row, so the presenter that shows it leaves its template parent alone.
        static RowContent()
        {
            SuffixProperty.Changed.AddClassHandler<RowContent>((row, e) => row.ReplaceLogicalChild(e));
            TogglesProperty.Changed.AddClassHandler<RowContent>((row, e) => row.ReplaceLogicalChild(e));
        }

        public string? IconKey
        {
            get => GetValue(IconKeyProperty);
            set => SetValue(IconKeyProperty, value);
        }

        public IBrush? IconBrush
        {
            get => GetValue(IconBrushProperty);
            set => SetValue(IconBrushProperty, value);
        }

        public string? Text
        {
            get => GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        public bool IsReadOnly
        {
            get => GetValue(IsReadOnlyProperty);
            set => SetValue(IsReadOnlyProperty, value);
        }

        public string? HighlightText
        {
            get => GetValue(HighlightTextProperty);
            set => SetValue(HighlightTextProperty, value);
        }

        public bool HasDisclosureCell
        {
            get => GetValue(HasDisclosureCellProperty);
            set => SetValue(HasDisclosureCellProperty, value);
        }

        public bool CanOpen
        {
            get => GetValue(CanOpenProperty);
            set => SetValue(CanOpenProperty, value);
        }

        public bool IsOpen
        {
            get => GetValue(IsOpenProperty);
            set => SetValue(IsOpenProperty, value);
        }

        // What follows the name, such as the badges of a row of the tree.
        public object? Suffix
        {
            get => GetValue(SuffixProperty);
            set => SetValue(SuffixProperty, value);
        }

        // The controls at the right end of the row.
        public object? Toggles
        {
            get => GetValue(TogglesProperty);
            set => SetValue(TogglesProperty, value);
        }

        // The parts exist after the template is applied.
        public Control? DisclosureCell => _disclosure;

        public Control? KindIcon => _kindIcon;

        public TextBoxEditable? NameBox => _name;

        private void ReplaceLogicalChild(AvaloniaPropertyChangedEventArgs e)
        {
            if (e.OldValue is ILogical old)
                LogicalChildren.Remove(old);

            if (e.NewValue is ILogical child)
                LogicalChildren.Add(child);
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            _icons = e.NameScope.Find<Control>("PART_Icons");
            _disclosure = e.NameScope.Find<Control>("PART_Disclosure");
            _chevron = e.NameScope.Find<Chevron>("PART_Chevron");
            _kindIcon = e.NameScope.Find<Control>("PART_KindIcon");
            _name = e.NameScope.Find<TextBoxEditable>("PART_Name");
            _toggles = e.NameScope.Find<Control>("PART_Toggles");
            ShowIconCell();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IconKeyProperty || change.Property == HasDisclosureCellProperty)
                ShowIconCell();
        }

        // A row without a cell and without an icon has no gap before its name.
        private void ShowIconCell()
        {
            if (_icons != null)
                _icons.IsVisible = HasDisclosureCell || !string.IsNullOrEmpty(IconKey);
        }

        // One rule for every row. A row that can not open has no disclosure, and its icon cell is a part of the empty area.
        public RowPart PartOf(object? source)
        {
            if (source is not Visual visual)
                return RowPart.Empty;

            if (_toggles != null && VisualContainment.Contains(_toggles, visual))
                return RowPart.Toggle;

            if (_icons != null && VisualContainment.Contains(_icons, visual))
                return IconPartOf(visual);

            if (_name != null && _name.IsOnText(visual))
                return RowPart.Name;

            return RowPart.Empty;
        }

        // The press is in the icon cell. The chevron cell is the disclosure, the rest of the cell is the kind icon.
        private RowPart IconPartOf(Visual visual)
        {
            if (!CanOpen)
                return RowPart.Empty;

            if (_disclosure != null && VisualContainment.Contains(_disclosure, visual))
                return RowPart.Disclosure;

            return RowPart.KindIcon;
        }

        public void StartRename()
        {
            if (_name != null)
                _name.IsEditing = true;
        }

        // A control that takes another row does not turn its chevron from the state of the row before.
        public void ShowOpenStateAtOnce()
        {
            if (_chevron == null)
                return;

            var turn = _chevron.Transitions;
            _chevron.Transitions = null;
            _chevron.Transitions = turn;
        }
    }
}
