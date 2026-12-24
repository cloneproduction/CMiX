// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.VisualTree;
using CMiX.Foundation.BaseControls;

namespace CMiX.Studio.Avalonia.Shell.Editing;

// Keeps the sync of a value view alive while the view is in the window and has a value.
public sealed class EditSyncLifetime<TValue, TSync>
    where TValue : class
    where TSync : class, IDisposable
{
    private readonly Visual view;
    private readonly StyledProperty<GenericValue<TValue>?> valueProperty;
    private readonly Func<GenericValue<TValue>, TSync> create;
    private readonly Action<TSync> show;
    private readonly Action<TSync> hide;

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

        Sync = create(value);
        show(Sync);
    }

    private void Release()
    {
        var sync = Sync;
        if (sync is null)
            return;

        Sync = null;
        hide(sync);
        sync.Dispose();
    }
}
