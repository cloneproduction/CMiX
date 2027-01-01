// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Threading;

namespace CMiX.Studio.Avalonia.Views.Shell.Areas;

// The editor of the node the project tree sends to the inspector (TreeInspector.InspectedNode). The DataContext is the TreeInspector.
public partial class PanelInspector : UserControl
{
    public PanelInspector()
    {
        InitializeComponent();
        editor.TemplateApplied += (_, _) =>
        {
            if (editor.Presenter is { } presenter)
                presenter.PropertyChanged += (_, e) =>
                {
                    if (e.Property == ContentPresenter.ChildProperty && e.NewValue is not null)
                        EditorViewsBuilt++;
                };
        };
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        editor.PropertyChanged += OnEditorPropertyChanged;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        editor.PropertyChanged -= OnEditorPropertyChanged;
        ReleaseEditorHeight();
        base.OnDetachedFromVisualTree(e);
    }

    // The cards of a new item come after the first frame (ContentControlNearView). The editor keeps its height until the cards near the
    // view are in, so the inspector keeps its scroll place. ApplicationIdle is below the priority of the cards.
    private void OnEditorPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != ContentControl.ContentProperty)
            return;

        editor.MinHeight = editor.Bounds.Height;
        Dispatcher.UIThread.Post(ReleaseEditorHeight, DispatcherPriority.ApplicationIdle);
    }

    private void ReleaseEditorHeight() => editor.ClearValue(MinHeightProperty);

    // The number of editor views that the data templates built. A budget test reads it.
    internal int EditorViewsBuilt { get; private set; }
}
