// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

namespace CMiX.UI.Panels;

public class ExpanderIndented : Expander
{
    static ExpanderIndented()
    {
        // A panel is open when it appears. The user closes what is not needed.
        IsExpandedProperty.OverrideDefaultValue<ExpanderIndented>(true);
        TogglesProperty.Changed.AddClassHandler<ExpanderIndented>((expander, e) => expander.ReplaceLogicalChild(e));
        SuffixProperty.Changed.AddClassHandler<ExpanderIndented>((expander, e) => expander.ReplaceLogicalChild(e));
    }

    // What follows the name in the header, as the suffix of an entry. It is a logical child of the expander, so it takes its DataContext.
    public static readonly StyledProperty<object?> SuffixProperty =
        AvaloniaProperty.Register<ExpanderIndented, object?>(nameof(Suffix));
    public object? Suffix
    {
        get => GetValue(SuffixProperty);
        set => SetValue(SuffixProperty, value);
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

    public static readonly DirectProperty<ExpanderIndented, Thickness> IndentationMarginProperty =
        AvaloniaProperty.RegisterDirect<ExpanderIndented, Thickness>(nameof(IndentationMargin), o => o.IndentationMargin);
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

    private ToggleButton? _toggle;
    private PanelSectionBody? _body;
    private Thickness _indentationMargin;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _toggle = e.NameScope.Find<ToggleButton>("PART_toggle");
        _body = e.NameScope.Find<PanelSectionBody>("PART_ContentPresenter");
        UpdateBleeds();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        UpdateBleeds();
    }

    // A section in a body has square corners, with or without the padding of the body.
    // The header is in the template of the toggle, so the toggle gets the class too.
    private void UpdateBleeds()
    {
        var bleeds = this.FindAncestorOfType<PanelSectionBody>() is not null;
        PseudoClasses.Set(":bleeds", bleeds);
        _toggle?.Classes.Set("bleeds", bleeds);
        _body?.UpdateLastSectionCorners();
    }

    // The space that the open body gives below its last part. It grows while the section opens.
    internal double SpaceBelow
    {
        get
        {
            if (_body?.GetVisualParent() is PanelCollapse collapse)
                return _body.Padding.Bottom * collapse.Progress;

            return 0;
        }
    }

    internal bool HasRoundBottom => !PseudoClasses.Contains(":bleeds") || PseudoClasses.Contains(":ends-round");

    // The section is at the bottom of a body with round corners, so its content takes the same corners.
    internal void SetEndsRound(bool endsRound)
    {
        PseudoClasses.Set(":ends-round", endsRound);
        _body?.UpdateLastSectionCorners();
    }
}
