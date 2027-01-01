// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Styling;
using Avalonia.VisualTree;
using CMiX.UI.Values;

namespace CMiX.UI.Panels;

// The body of a card and of a section: it holds the content with its padding.
// Tab and Shift+Tab in an edit box go from value to value inside the body. The parts inside the body do not clip.
// The body gives its side inset to the sections inside it, so a section can reach the edges of the body.
// An open section at the bottom reaches the bottom of the body: the section gives the space below the last part, and the body gives none.
public class PanelSectionBody : ContentPresenter
{
    static PanelSectionBody()
    {
        EditCycle.IsLoopProperty.OverrideDefaultValue<PanelSectionBody>(true);
    }

    // The left and the right of the padding of the nearest body above that has a side padding. It is 0 when no such body is above.
    public static readonly AttachedProperty<Thickness> InsetProperty =
        AvaloniaProperty.RegisterAttached<PanelSectionBody, Control, Thickness>("Inset", inherits: true);

    public static Thickness GetInset(Control control) => control.GetValue(InsetProperty);
    public static void SetInset(Control control, Thickness value) => control.SetValue(InsetProperty, value);

    // The number of bodies above. A section takes its background from it. It is 0 when no body is above.
    public static readonly AttachedProperty<int> DepthProperty =
        AvaloniaProperty.RegisterAttached<PanelSectionBody, Control, int>("Depth", inherits: true);

    public static int GetDepth(Control control) => control.GetValue(DepthProperty);
    public static void SetDepth(Control control, int value) => control.SetValue(DepthProperty, value);

    // True when the body is a surface of its own, as the body of a card: the depth starts again at 1.
    public static readonly StyledProperty<bool> StartsSurfaceProperty =
        AvaloniaProperty.Register<PanelSectionBody, bool>(nameof(StartsSurface));

    public bool StartsSurface
    {
        get => GetValue(StartsSurfaceProperty);
        set => SetValue(StartsSurfaceProperty, value);
    }

    // A weak reference: a hidden body is not measured, and it must not keep the section of the content before in the memory.
    private readonly WeakReference<ExpanderIndented?> _lastSection = new(null);
    private double _spaceOfLastSection;

    protected override Size MeasureOverride(Size availableSize)
    {
        var size = base.MeasureOverride(availableSize);
        UpdateLastSection();
        return size.WithHeight(size.Height - _spaceOfLastSection);
    }

    // The content keeps its height: only the padding below it gets smaller.
    protected override Size ArrangeOverride(Size finalSize)
    {
        base.ArrangeOverride(finalSize.WithHeight(finalSize.Height + _spaceOfLastSection));
        return finalSize;
    }

    private void UpdateLastSection()
    {
        ExpanderIndented? last = null;
        if (Child is not null)
            last = StackPanelSections.LastPartOf(Child) as ExpanderIndented;

        _lastSection.TryGetTarget(out var before);
        if (last != before)
        {
            before?.SetEndsRound(false);
            _lastSection.SetTarget(last);
            UpdateLastSectionCorners();
        }

        _spaceOfLastSection = 0;
        if (last is not null)
            _spaceOfLastSection = Math.Min(Padding.Bottom, last.SpaceBelow);
    }

    internal void UpdateLastSectionCorners()
    {
        if (_lastSection.TryGetTarget(out var last))
            last.SetEndsRound(HasRoundBottom);
    }

    private bool HasRoundBottom
    {
        get
        {
            if (TemplatedParent is ExpanderIndented section)
                return section.HasRoundBottom;

            return TemplatedParent is Expander && Padding.Bottom > 0;
        }
    }

    private Visual? _parent;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _parent = this.GetVisualParent();
        if (_parent is not null)
            _parent.PropertyChanged += OnParentPropertyChanged;
        UpdateDepth();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (_parent is not null)
            _parent.PropertyChanged -= OnParentPropertyChanged;
        _parent = null;
    }

    private void OnParentPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == DepthProperty)
            UpdateDepth();
    }

    private void UpdateDepth()
    {
        if (StartsSurface)
        {
            SetDepth(this, 1);
            return;
        }

        var above = 0;
        if (_parent is not null)
            above = _parent.GetValue(DepthProperty);
        SetDepth(this, above + 1);
    }

    // A body with no side padding gives no inset: the sections inside it take the inset of the body above.
    private void UpdateInset()
    {
        if (Padding.Left == 0 && Padding.Right == 0)
        {
            ClearValue(InsetProperty);
            return;
        }

        SetInset(this, new Thickness(Padding.Left, 0, Padding.Right, 0));
    }

    private readonly Style _noClip = new(selector => Selectors.Or(selector.Is<ContentControl>(), selector.Is<ItemsControl>()))
    {
        Setters = { new Setter(ClipToBoundsProperty, false) }
    };

    // The content has its style before the body exists, so the body adds its style again for each new child.
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == PaddingProperty)
            UpdateInset();

        if (change.Property == StartsSurfaceProperty)
            UpdateDepth();

        if (change.Property == ChildProperty)
        {
            Styles.Remove(_noClip);
            Styles.Add(_noClip);
        }
    }
}
