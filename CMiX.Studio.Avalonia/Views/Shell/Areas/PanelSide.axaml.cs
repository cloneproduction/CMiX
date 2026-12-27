// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using System.Collections.Specialized;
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

    public static readonly DirectProperty<PanelSide, PreviewSource?> ShownPreviewSourceProperty =
        AvaloniaProperty.RegisterDirect<PanelSide, PreviewSource?>(nameof(ShownPreviewSource), panel => panel.ShownPreviewSource,
                                                                   (panel, value) => panel.ShownPreviewSource = value,
                                                                   defaultBindingMode: BindingMode.TwoWay);

    // The preview source of the Source. A source that is not in the list gives Preview and keeps the Source, so it shows again
    // when its output comes back. A pick writes the Source. A null from the list writes nothing: the list gives it when it loses
    // the selected source.
    public PreviewSource? ShownPreviewSource
    {
        get => shownPreviewSource;
        set
        {
            if (value is null)
                return;

            if (value.IsPreview)
                Source = null;
            else
                Source = value.Text;
        }
    }

    public static readonly DirectProperty<PanelSide, PreviewReceiver?> ShownPreviewReceiverProperty =
        AvaloniaProperty.RegisterDirect<PanelSide, PreviewReceiver?>(nameof(ShownPreviewReceiver), panel => panel.ShownPreviewReceiver);

    // The receiver of the ShownPreviewSource. The panels on one source share it.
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
            ((INotifyCollectionChanged)listenedSources.Sources).CollectionChanged += OnSourcesChanged;
    }

    private void StopListeningToSources()
    {
        if (listenedSources is not null)
            ((INotifyCollectionChanged)listenedSources.Sources).CollectionChanged -= OnSourcesChanged;

        listenedSources = null;
    }

    private void OnSourcesChanged(object? sender, NotifyCollectionChangedEventArgs e) => ShowSource();

    private void ShowSource()
    {
        if (Context is null)
            return;

        var source = Context.PreviewSources.SourceOf(Source);
        SetAndRaise(ShownPreviewSourceProperty, ref shownPreviewSource, source);
        ShownPreviewReceiver = Context.PreviewReceivers.ReceiverOf(source.SenderName);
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
