// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Threading;
using CMiX.UI.Themes;

namespace CMiX.UI.Panels;

// Opens and closes its content with an animation of its height when IsExpanded changes.
public class PanelCollapse : Decorator
{
    public static readonly StyledProperty<bool> IsExpandedProperty =
        AvaloniaProperty.Register<PanelCollapse, bool>(nameof(IsExpanded));

    public bool IsExpanded
    {
        get => GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    // How much of the content shows, from 0 (closed) to 1 (open). The animation is a transition of this property.
    public static readonly StyledProperty<double> ProgressProperty =
        AvaloniaProperty.Register<PanelCollapse, double>(nameof(Progress));

    public double Progress
    {
        get => GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public static readonly StyledProperty<TimeSpan> DurationProperty =
        AvaloniaProperty.Register<PanelCollapse, TimeSpan>(nameof(Duration), ThemeMotion.Duration);

    public TimeSpan Duration
    {
        get => GetValue(DurationProperty);
        set => SetValue(DurationProperty, value);
    }

    static PanelCollapse()
    {
        AffectsMeasure<PanelCollapse>(ProgressProperty);

        IsExpandedProperty.Changed.AddClassHandler<PanelCollapse>((panel, _) => panel.OnIsExpandedChanged());
        ProgressProperty.Changed.AddClassHandler<PanelCollapse>((panel, _) => panel.OnProgressChanged());
        ChildProperty.Changed.AddClassHandler<PanelCollapse>((panel, _) => panel.UpdateChildVisibility());
        DurationProperty.Changed.AddClassHandler<PanelCollapse>((panel, _) => panel.UpdateTransition());
    }

    // The control that asked to scroll into view while the content opens. Its place is right only when the content is open.
    private Control? _sought;

    public PanelCollapse()
    {
        AddHandler(RequestBringIntoViewEvent, OnRequestBringIntoView);
        Loaded += (_, _) => UpdateTransition();
    }

    private void OnRequestBringIntoView(object? sender, RequestBringIntoViewEventArgs e)
    {
        if (IsExpanded && Progress < 1)
            _sought = e.TargetObject as Control;
    }

    private void ShowSought()
    {
        _sought?.BringIntoView();
        _sought = null;
    }

    private void OnIsExpandedChanged()
    {
        if (!IsExpanded)
            _sought = null;
        UpdateChildVisibility();
        Progress = IsExpanded ? 1 : 0;
    }

    // The content is clipped only while the panel moves. At rest it is open and free, as it was without the panel.
    private void OnProgressChanged()
    {
        ClipToBounds = Progress < 1;
        UpdateChildVisibility();
        // After the layout of the open content.
        if (Progress == 1 && _sought is not null)
            Dispatcher.UIThread.Post(ShowSought, DispatcherPriority.Background);
    }

    // A closed content takes no focus and no pointer. It shows before an opening, because a hidden control has no size.
    private void UpdateChildVisibility()
    {
        if (Child is not null)
            Child.IsVisible = IsExpanded || Progress > 0;
    }

    // The first state shows at once. The animation starts after the panel is loaded.
    private void UpdateTransition()
    {
        if (!IsLoaded)
            return;

        Transitions = [new DoubleTransition { Property = ProgressProperty, Duration = Duration, Easing = ThemeMotion.Easing }];
    }

    // The content is measured once at full size, so the animation does not lay it out again.
    protected override Size MeasureOverride(Size availableSize)
    {
        if (Child is null)
            return default;

        Child.Measure(new Size(availableSize.Width, double.PositiveInfinity));
        return new Size(Child.DesiredSize.Width, Child.DesiredSize.Height * Progress);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Child?.Arrange(new Rect(0, 0, finalSize.Width, Child.DesiredSize.Height));
        return finalSize;
    }
}
