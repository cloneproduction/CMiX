// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.UI.Areas;

namespace CMiX.Studio.Avalonia.Views.Shell.Areas;

// A panel of the window with a ComboBox at the top, in which the user picks what the panel shows.
public partial class PanelSide : UserControl
{
    public static readonly StyledProperty<PanelChoice?> ChoiceProperty =
        AvaloniaProperty.Register<PanelSide, PanelChoice?>(nameof(Choice), defaultBindingMode: BindingMode.TwoWay);

    public PanelChoice? Choice
    {
        get => GetValue(ChoiceProperty);
        set => SetValue(ChoiceProperty, value);
    }

    public static readonly StyledProperty<IEnumerable?> ChoicesProperty =
        AvaloniaProperty.Register<PanelSide, IEnumerable?>(nameof(Choices), PanelChoice.All);

    public IEnumerable? Choices
    {
        get => GetValue(ChoicesProperty);
        set => SetValue(ChoicesProperty, value);
    }

    public static readonly StyledProperty<Main?> ContextProperty =
        AvaloniaProperty.Register<PanelSide, Main?>(nameof(Context));

    // The view model that the views of the choices show.
    public Main? Context
    {
        get => GetValue(ContextProperty);
        set => SetValue(ContextProperty, value);
    }

    public static readonly StyledProperty<string?> SourceProperty =
        AvaloniaProperty.Register<PanelSide, string?>(nameof(Source), defaultBindingMode: BindingMode.TwoWay);

    // The Text of the source that the panel shows, as the Source of the area. Null gives the first source.
    public string? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public static readonly DirectProperty<PanelSide, bool> ShowsPreviewProperty =
        AvaloniaProperty.RegisterDirect<PanelSide, bool>(nameof(ShowsPreview), panel => panel.ShowsPreview,
                                                         (panel, value) => panel.ShowsPreview = value,
                                                         defaultBindingMode: BindingMode.TwoWay);

    // True while the panel shows the Preview source. An output of the Source that no visible root item uses gives Preview and keeps
    // the Source, so the output shows again when it comes back. A click on the Preview toggle picks Preview.
    public bool ShowsPreview
    {
        get => shownPreviewSource?.IsPreview == true;
        set
        {
            if (value)
                Source = null;
        }
    }

    public static readonly DirectProperty<PanelSide, PreviewSource?> ShownOutputSourceProperty =
        AvaloniaProperty.RegisterDirect<PanelSide, PreviewSource?>(nameof(ShownOutputSource), panel => panel.ShownOutputSource,
                                                                   (panel, value) => panel.ShownOutputSource = value,
                                                                   defaultBindingMode: BindingMode.TwoWay);

    // The output that the panel shows, or null while it shows Preview. A pick of a used output writes the Source. A null from the
    // list and an unused output write nothing: the list gives null when it loses the selected output.
    public PreviewSource? ShownOutputSource
    {
        get
        {
            if (shownPreviewSource is null || shownPreviewSource.IsPreview)
                return null;

            return shownPreviewSource;
        }
        set
        {
            if (value is { IsUsed: true })
                Source = value.Text;
        }
    }

    public static readonly DirectProperty<PanelSide, PreviewReceiver?> ShownPreviewReceiverProperty =
        AvaloniaProperty.RegisterDirect<PanelSide, PreviewReceiver?>(nameof(ShownPreviewReceiver), panel => panel.ShownPreviewReceiver);

    // The receiver of the shown source. The panels on one source share it.
    public PreviewReceiver? ShownPreviewReceiver
    {
        get => shownPreviewReceiver;
        private set => SetAndRaise(ShownPreviewReceiverProperty, ref shownPreviewReceiver, value);
    }

    private PreviewSource? shownPreviewSource;
    private PreviewReceiver? shownPreviewReceiver;
    private PreviewSources? listenedSources;

    public PanelSide()
    {
        InitializeComponent();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ContextProperty && listenedSources is not null)
            ListenToSources();

        if (change.Property == SourceProperty || change.Property == ContextProperty)
            ShowSource();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ListenToSources();
        ShowSource();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopListeningToSources();
        base.OnDetachedFromVisualTree(e);
    }

    private void ListenToSources()
    {
        StopListeningToSources();
        listenedSources = Context?.PreviewSources;
        if (listenedSources is not null)
            listenedSources.Changed += ShowSource;
    }

    private void StopListeningToSources()
    {
        if (listenedSources is not null)
            listenedSources.Changed -= ShowSource;

        listenedSources = null;
    }

    private void ShowSource()
    {
        if (Context is null)
            return;

        var showedPreview = ShowsPreview;
        var shownOutput = ShownOutputSource;
        shownPreviewSource = Context.PreviewSources.SourceOf(Source);
        RaisePropertyChanged(ShowsPreviewProperty, showedPreview, ShowsPreview);
        RaisePropertyChanged(ShownOutputSourceProperty, shownOutput, ShownOutputSource);
        ShownPreviewReceiver = Context.PreviewReceivers.ReceiverOf(shownPreviewSource.SenderName);
    }

    // The area of the panel is never lower than the bar and the outline around it. The bar is measured with no
    // limit on its height: a measure inside the room of the area would follow the area down at every layout pass.
    protected override Size MeasureOverride(Size availableSize)
    {
        bar.Measure(new Size(availableSize.Width, double.PositiveInfinity));
        var least = bar.DesiredSize.Height + surface.BorderThickness.Top + surface.BorderThickness.Bottom;
        var size = base.MeasureOverride(availableSize);
        AreaLeastHeight.SetValue(this, least);
        return size;
    }
}
