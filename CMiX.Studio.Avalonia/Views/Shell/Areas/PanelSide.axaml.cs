// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tree;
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

    public static readonly StyledProperty<string?> PanelSettingsProperty =
        AvaloniaProperty.Register<PanelSide, string?>(nameof(PanelSettings), defaultBindingMode: BindingMode.TwoWay);

    // The view state of the panel, as the PanelSettings of the area. Null gives the defaults.
    public string? PanelSettings
    {
        get => GetValue(PanelSettingsProperty);
        set => SetValue(PanelSettingsProperty, value);
    }

    public static readonly DirectProperty<PanelSide, TreeViewSettings> TreeViewSettingsProperty =
        AvaloniaProperty.RegisterDirect<PanelSide, TreeViewSettings>(nameof(TreeViewSettings), panel => panel.TreeViewSettings);

    // The toggles of the filter popover of the tree, read from PanelSettings. A change of a toggle writes PanelSettings.
    public TreeViewSettings TreeViewSettings
    {
        get => treeViewSettings;
        private set => SetAndRaise(TreeViewSettingsProperty, ref treeViewSettings, value);
    }

    public static readonly DirectProperty<PanelSide, PreviewArea?> PreviewAreaProperty =
        AvaloniaProperty.RegisterDirect<PanelSide, PreviewArea?>(nameof(PreviewArea), panel => panel.PreviewArea);

    // The state of the Preview. It is null before the first Context. It stays while the panel is out of the window.
    public PreviewArea? PreviewArea
    {
        get => previewArea;
        private set => SetAndRaise(PreviewAreaProperty, ref previewArea, value);
    }

    private PreviewArea? previewArea;
    private Main? previewAreaContext;
    private TreeViewSettings treeViewSettings = new();
    private bool isReadingGuides;

    public PanelSide()
    {
        treeViewSettings.PropertyChanged += OnTreeViewSettingChanged;
        InitializeComponent();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        // The Context is null while the panel is out of the window. The same Context then comes back and keeps the area.
        if (change.Property == ContextProperty && Context != previewAreaContext)
            CreatePreviewArea();

        if (change.Property == SourceProperty && PreviewArea is not null)
            PreviewArea.Source = Source;

        if (change.Property == PanelSettingsProperty)
        {
            ReadTreeViewSettings();
            ReadGuides();
        }
    }

    // The text that a toggle or a guide wrote gives the same toggles, so they stay the same object.
    private void ReadTreeViewSettings()
    {
        var read = TreeViewSettings.Read(PanelSettings);
        if (read.Write() == treeViewSettings.Write())
            return;

        treeViewSettings.PropertyChanged -= OnTreeViewSettingChanged;
        TreeViewSettings = read;
        treeViewSettings.PropertyChanged += OnTreeViewSettingChanged;
    }

    private void OnTreeViewSettingChanged(object? sender, PropertyChangedEventArgs e) => PanelSettings = treeViewSettings.WriteInto(PanelSettings);

    // PanelSettings is null while the panel is out of the window. The read must not write that into the area.
    private void ReadGuides()
    {
        isReadingGuides = true;
        try
        {
            PreviewArea?.Guides.ReadFrom(PanelSettings);
        }
        finally
        {
            isReadingGuides = false;
        }
    }

    private void CreatePreviewArea()
    {
        if (Context is null)
            return;

        StopListeningToPreviewArea();
        previewAreaContext = Context;
        PreviewArea = Context.CreatePreviewArea();
        PreviewArea.Source = Source;
        ReadGuides();
        if (this.IsAttachedToVisualTree())
            ListenToPreviewArea();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ListenToPreviewArea();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopListeningToPreviewArea();
        base.OnDetachedFromVisualTree(e);
    }

    private void ListenToPreviewArea()
    {
        StopListeningToPreviewArea();
        if (PreviewArea is null)
            return;

        PreviewArea.Source = Source;
        PreviewArea.PropertyChanged += OnPreviewAreaChanged;
        PreviewArea.Guides.PropertyChanged += OnGuidesChanged;
        PreviewArea.Attach();
    }

    private void StopListeningToPreviewArea()
    {
        if (PreviewArea is null)
            return;

        PreviewArea.Detach();
        PreviewArea.Guides.PropertyChanged -= OnGuidesChanged;
        PreviewArea.PropertyChanged -= OnPreviewAreaChanged;
    }

    private void OnPreviewAreaChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PreviewArea.Source) && PreviewArea is not null && PreviewArea.Source != Source)
            Source = PreviewArea.Source;
    }

    private void OnGuidesChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!isReadingGuides && PreviewArea is not null)
            PanelSettings = PreviewArea.Guides.WriteInto(PanelSettings);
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
