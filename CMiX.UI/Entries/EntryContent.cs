// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.LogicalTree;
using Avalonia.Media;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.KeyHints;
using CMiX.UI.VisualTree;

namespace CMiX.UI.Entries
{
    // The content of a one line item: the chevron cell, the kind icon, the name with its suffix and the toggles at the right end.
    // An entry of the tree, the title of the inspector, a composable entry and the header of a card draw it. The host draws the surface around it.
    public class EntryContent : TemplatedControl
    {
        private Control? _disclosure;
        private Chevron? _chevron;
        private Control? _kindIcon;
        private TextBoxEditable? _name;
        private Control? _toggles;

        public static readonly StyledProperty<string?> IconKeyProperty =
            AvaloniaProperty.Register<EntryContent, string?>(nameof(IconKey));

        public string? IconKey
        {
            get => GetValue(IconKeyProperty);
            set => SetValue(IconKeyProperty, value);
        }

        public static readonly StyledProperty<IBrush?> IconBrushProperty =
            AvaloniaProperty.Register<EntryContent, IBrush?>(nameof(IconBrush));

        public IBrush? IconBrush
        {
            get => GetValue(IconBrushProperty);
            set => SetValue(IconBrushProperty, value);
        }

        public static readonly StyledProperty<string?> TextProperty =
            AvaloniaProperty.Register<EntryContent, string?>(nameof(Text), defaultBindingMode: BindingMode.TwoWay);

        public string? Text
        {
            get => GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        public static readonly StyledProperty<bool> IsReadOnlyProperty =
            AvaloniaProperty.Register<EntryContent, bool>(nameof(IsReadOnly));

        public bool IsReadOnly
        {
            get => GetValue(IsReadOnlyProperty);
            set => SetValue(IsReadOnlyProperty, value);
        }

        public static readonly StyledProperty<string?> HighlightTextProperty =
            AvaloniaProperty.Register<EntryContent, string?>(nameof(HighlightText));

        public string? HighlightText
        {
            get => GetValue(HighlightTextProperty);
            set => SetValue(HighlightTextProperty, value);
        }

        // An entry of a tree has the cell also when it can not open, so the icons of all entries line up.
        public static readonly StyledProperty<bool> HasDisclosureCellProperty =
            AvaloniaProperty.Register<EntryContent, bool>(nameof(HasDisclosureCell));

        public bool HasDisclosureCell
        {
            get => GetValue(HasDisclosureCellProperty);
            set => SetValue(HasDisclosureCellProperty, value);
        }

        public static readonly StyledProperty<bool> CanOpenProperty =
            AvaloniaProperty.Register<EntryContent, bool>(nameof(CanOpen));

        public bool CanOpen
        {
            get => GetValue(CanOpenProperty);
            set => SetValue(CanOpenProperty, value);
        }

        public static readonly StyledProperty<bool> IsOpenProperty =
            AvaloniaProperty.Register<EntryContent, bool>(nameof(IsOpen), defaultBindingMode: BindingMode.TwoWay);

        public bool IsOpen
        {
            get => GetValue(IsOpenProperty);
            set => SetValue(IsOpenProperty, value);
        }

        public static readonly StyledProperty<object?> SuffixProperty =
            AvaloniaProperty.Register<EntryContent, object?>(nameof(Suffix));

        // What follows the name, such as the badges of an entry of the tree.
        public object? Suffix
        {
            get => GetValue(SuffixProperty);
            set => SetValue(SuffixProperty, value);
        }

        public static readonly StyledProperty<object?> TogglesProperty =
            AvaloniaProperty.Register<EntryContent, object?>(nameof(Toggles));

        // The controls at the right end of the entry.
        public object? Toggles
        {
            get => GetValue(TogglesProperty);
            set => SetValue(TogglesProperty, value);
        }

        // A suffix or toggles control is a logical child of the entry, so the presenter that shows it leaves its template parent alone.
        static EntryContent()
        {
            SuffixProperty.Changed.AddClassHandler<EntryContent>((entry, e) => entry.ReplaceLogicalChild(e));
            TogglesProperty.Changed.AddClassHandler<EntryContent>((entry, e) => entry.ReplaceLogicalChild(e));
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
            _disclosure = e.NameScope.Find<Control>("PART_Disclosure");
            _chevron = e.NameScope.Find<Chevron>("PART_Chevron");
            _kindIcon = e.NameScope.Find<Control>("PART_KindIcon");
            _name = e.NameScope.Find<TextBoxEditable>("PART_Name");
            _toggles = e.NameScope.Find<Control>("PART_Toggles");
        }

        // One rule for every entry. An entry that can not open has no disclosure, and its icons are a part of the empty area.
        public EntryPart PartOf(object? source)
        {
            if (source is not Visual visual)
                return EntryPart.Empty;

            if (_toggles is not null && VisualContainment.Contains(_toggles, visual))
                return EntryPart.Toggle;

            if (IsInIcons(visual))
                return IconPartOf(visual);

            if (_name is not null && _name.IsOnText(visual))
                return EntryPart.Name;

            return EntryPart.Empty;
        }

        // The icons are the chevron box and the kind icon.
        private bool IsInIcons(Visual visual)
        {
            if (_disclosure is not null && VisualContainment.Contains(_disclosure, visual))
                return true;

            return _kindIcon is not null && VisualContainment.Contains(_kindIcon, visual);
        }

        // The press is on an icon. The chevron box is the disclosure, the other icon is the kind icon.
        private EntryPart IconPartOf(Visual visual)
        {
            if (_disclosure is not null && VisualContainment.Contains(_disclosure, visual))
                return OpenablePart(EntryPart.Disclosure);

            return OpenablePart(EntryPart.KindIcon);
        }

        private EntryPart OpenablePart(EntryPart icon)
        {
            if (!CanOpen)
                return EntryPart.Empty;

            return icon;
        }

        // Each part shows the hints of what a press on it does. The empty area is the entry itself. A tree entry does not call it.
        public void ShowHints(EntryPartHints hints)
        {
            KeyHintSource.SetHints(this, hints.Empty);
            if (_disclosure is not null)
                KeyHintSource.SetHints(_disclosure, hints.Of(OpenablePart(EntryPart.Disclosure)));
            if (_kindIcon is not null)
                KeyHintSource.SetHints(_kindIcon, hints.Of(OpenablePart(EntryPart.KindIcon)));
            if (_name is not null)
                KeyHintSource.SetHints(_name.TextPart, hints.Name);
        }

        public void StartRename()
        {
            if (_name is not null)
                _name.IsEditing = true;
        }

        // A control that takes another entry does not turn its chevron from the state of the entry before.
        public void ShowOpenStateAtOnce()
        {
            if (_chevron is null)
                return;

            var turn = _chevron.Transitions;
            _chevron.Transitions = null;
            _chevron.Transitions = turn;
        }
    }
}
