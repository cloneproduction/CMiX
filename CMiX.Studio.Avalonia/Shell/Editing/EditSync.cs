// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Input;
using CMiX.Foundation.BaseControls;
using CommunityToolkit.Mvvm.ComponentModel;
using IEditorData = CMiX.UI.Values.IEditorData;

namespace CMiX.Studio.Avalonia.Shell.Editing;

// Keeps the data of an editor and a Core value the same, in both directions.
// An edit writes only a value that differs from the Core value, so a change of the selection writes nothing.
// A load and a restore of the selection write nothing.
public abstract class EditSync<TValue, TEdit> : ObservableObject, IDraggable, IDisposable
    where TValue : class
    where TEdit : IEditorData
{
    private readonly GenericValue<TValue> value;
    private bool loading;

    protected EditSync(GenericValue<TValue> value, TEdit editor)
    {
        this.value = value;
        Editor = editor;
    }

    public TEdit Editor { get; }

    // The indices of the selected points, steps or stops, in the order of the selection.
    internal abstract IReadOnlyList<int> Selection { get; }

    internal abstract int PointCount { get; }

    public ICommand ResetCommand => value.ResetCommand;

    // The value that Reset restores. Null when the Core value has no default.
    protected TValue? DefaultValue => value.OriginalValue;

    // A drag in the editor is one undo step and one send, as a drag of a number.
    public IValueDrag BeginDrag() => value.BeginDrag();

    protected abstract TValue ValueOf(TEdit editor);

    protected abstract void Load(TEdit editor, TValue value);

    protected abstract void Select(TEdit editor, IReadOnlyList<int> selection);

    // The editor is new, and it has as many points as at the time of the selection.
    internal void RestoreSelection(IReadOnlyList<int> selection) => ChangeWithoutWrite(() => Select(Editor, selection));

    // Each subclass calls it at the end of its constructor.
    protected void Start()
    {
        LoadEditor();
        Editor.Changed += OnEditorChanged;
        value.PropertyChanged += OnValueChanged;
    }

    // Raises the properties of the active item, at each change of the editor and before the write.
    protected virtual void ShowActive()
    {
    }

    private void OnEditorChanged(object? sender, EventArgs e)
    {
        ShowActive();
        if (!loading)
            WriteValue();
    }

    private void WriteValue()
    {
        var edited = ValueOf(Editor);
        if (edited.Equals(value.Value))
            return;

        value.Value = edited;
    }

    private void OnValueChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GenericValue<TValue>.Value))
            LoadEditor();
    }

    // A value that the editor already shows is not loaded again, so the selection stays.
    private void LoadEditor()
    {
        if (value.Value is null)
            return;
        if (value.Value.Equals(ValueOf(Editor)))
            return;

        ChangeWithoutWrite(() => Load(Editor, value.Value));
    }

    // The editor can correct the value that it loads, so its points can differ from the value with no edit of the user.
    private void ChangeWithoutWrite(Action change)
    {
        loading = true;
        try
        {
            change();
        }
        finally
        {
            loading = false;
        }
    }

    public void Dispose()
    {
        Editor.Changed -= OnEditorChanged;
        value.PropertyChanged -= OnValueChanged;
    }
}
