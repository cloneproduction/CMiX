// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls.Primitives;
using CMiX.UI.Values;

namespace CMiX.UI.Controls.Graphs;

// The base of an editor of a graph. It watches the data of the editor while the editor is in the visual tree,
// and it holds the reset command of the menu.
public abstract class EditorGraphBase : TemplatedControl
{
    private readonly EditorDataWatcher _watcher;

    protected EditorGraphBase()
    {
        _watcher = new EditorDataWatcher(Data_Changed);
        ValueMenu.Follow(this, ResetCommandProperty);
    }

    public static readonly StyledProperty<ICommand?> ResetCommandProperty =
        AvaloniaProperty.Register<EditorGraphBase, ICommand?>(nameof(ResetCommand));
    public ICommand? ResetCommand
    {
        get => GetValue(ResetCommandProperty);
        set => SetValue(ResetCommandProperty, value);
    }

    // The curve, the ramp or the steps of the editor.
    protected abstract IEditorData? Data { get; }

    // The editor shows its data again.
    protected abstract void OnDataChanged();

    // The editor calls it when its data property has another object.
    protected void WatchData()
    {
        if (VisualRoot is not null)
            _watcher.Watch(Data);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _watcher.Watch(Data);
        OnDataChanged();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _watcher.Watch(null);
    }

    private void Data_Changed(object? sender, EventArgs e) => OnDataChanged();
}
