// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.VisualTree;
using CMiX.Foundation.BaseControls;
using IEditorData = CMiX.UI.Values.IEditorData;

namespace CMiX.Studio.Avalonia.Shell.Editing;

// Keeps the sync of a value view alive while the view is in the window and has a value. The next sync of the value gets the selection of the last one.
public sealed class EditSyncLifetime<TValue, TEdit, TSync>
    where TValue : class
    where TEdit : IEditorData
    where TSync : EditSync<TValue, TEdit>
{
    private readonly Visual view;
    private readonly StyledProperty<GenericValue<TValue>?> valueProperty;
    private readonly Func<GenericValue<TValue>, TSync> create;
    private readonly Action<TSync> show;
    private readonly Action<TSync> hide;
    private EditorSelections selections = new();
    private GenericValue<TValue>? valueOfSync;

    public EditSyncLifetime(
        Visual view,
        StyledProperty<GenericValue<TValue>?> valueProperty,
        Func<GenericValue<TValue>, TSync> create,
        Action<TSync> show,
        Action<TSync> hide)
    {
        this.view = view;
        this.valueProperty = valueProperty;
        this.create = create;
        this.show = show;
        this.hide = hide;
        view.AttachedToVisualTree += View_AttachedToVisualTree;
        view.DetachedFromVisualTree += View_DetachedFromVisualTree;
        view.PropertyChanged += View_PropertyChanged;
    }

    // The live sync. It is set before the show callback and null before the hide callback.
    public TSync? Sync { get; private set; }

    private void View_AttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e) => Rebuild();

    private void View_DetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e) => Release();

    private void View_PropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == valueProperty)
            Rebuild();
    }

    private void Rebuild()
    {
        Release();
        var value = view.GetValue(valueProperty);
        if (!view.IsAttachedToVisualTree() || value is null)
            return;

        // At the release, the view can be out of its window and have another value.
        selections = EditorSelections.Around(view);
        valueOfSync = value;
        Sync = create(value);
        selections.Restore(value, Sync);
        show(Sync);
    }

    private void Release()
    {
        var sync = Sync;
        if (sync is null)
            return;

        selections.Keep(valueOfSync!, sync);
        valueOfSync = null;
        Sync = null;
        hide(sync);
        sync.Dispose();
    }
}
