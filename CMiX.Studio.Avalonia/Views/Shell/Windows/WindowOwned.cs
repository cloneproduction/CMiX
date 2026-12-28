// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;

namespace CMiX.Studio.Avalonia.Views.Shell.Windows;

// A window that the main window owns, as Preferences: a title bar with an icon, the title and a close button.
// A press on the title bar moves the window. Escape closes it. Its theme is in Themes/Styles/WindowOwned.axaml.
public class WindowOwned : Window
{
    public static readonly StyledProperty<string?> IconKeyProperty =
        AvaloniaProperty.Register<WindowOwned, string?>(nameof(IconKey));

    public string? IconKey
    {
        get => GetValue(IconKeyProperty);
        set => SetValue(IconKeyProperty, value);
    }

    // The first size of the content. The theme gives the default.
    public static readonly StyledProperty<double> FirstWidthProperty =
        AvaloniaProperty.Register<WindowOwned, double>(nameof(FirstWidth), double.NaN);

    public double FirstWidth
    {
        get => GetValue(FirstWidthProperty);
        set => SetValue(FirstWidthProperty, value);
    }

    public static readonly StyledProperty<double> FirstHeightProperty =
        AvaloniaProperty.Register<WindowOwned, double>(nameof(FirstHeight), double.NaN);

    public double FirstHeight
    {
        get => GetValue(FirstHeightProperty);
        set => SetValue(FirstHeightProperty, value);
    }

    private Border? titleBar;

    private Button? closeWindowButton;

    private ContentPresenter? contentPresenter;

    public WindowOwned()
    {
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
    }

    // A window type that derives from this one takes its theme.
    protected override Type StyleKeyOverride => typeof(WindowOwned);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (titleBar is not null)
            titleBar.PointerPressed -= OnTitleBarPointerPressed;
        if (closeWindowButton is not null)
            closeWindowButton.Click -= OnCloseWindowClick;

        base.OnApplyTemplate(e);

        titleBar = e.NameScope.Find<Border>("titleBar");
        contentPresenter = e.NameScope.Find<ContentPresenter>("PART_ContentPresenter");
        closeWindowButton = e.NameScope.Find<Button>("closeWindowButton");
        if (titleBar is not null)
            titleBar.PointerPressed += OnTitleBarPointerPressed;
        if (closeWindowButton is not null)
            closeWindowButton.Click += OnCloseWindowClick;
    }

    // The window opens at the first size of its content, then the content follows the window.
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        SizeToContent = SizeToContent.Manual;
        if (contentPresenter is null)
            return;

        contentPresenter.Width = double.NaN;
        contentPresenter.Height = double.NaN;
        WindowFit.FitToScreen(this);
    }

    private void OnCloseWindowClick(object? sender, RoutedEventArgs e) => Close();

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key != Key.Escape)
            return;

        Close();
        e.Handled = true;
    }

    private void OnTitleBarPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is ILogical source && source.FindLogicalAncestorOfType<Button>(true) is not null)
            return;

        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }
}
