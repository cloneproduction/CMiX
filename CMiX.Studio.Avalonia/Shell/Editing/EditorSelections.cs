// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using CMiX.Foundation.BaseControls;
using IEditorData = CMiX.UI.Values.IEditorData;

namespace CMiX.Studio.Avalonia.Shell.Editing;

// The last selection of the editor of each value, for one window. A value that nothing else uses leaves the memory with its selection.
internal sealed class EditorSelections
{
    // The indices are in the order of the selection.
    private sealed record Selection(IReadOnlyList<int> Indices, int PointCount);

    private static readonly AttachedProperty<EditorSelections?> InstanceProperty =
        AvaloniaProperty.RegisterAttached<EditorSelections, TopLevel, EditorSelections?>("Instance");

    private readonly ConditionalWeakTable<object, Selection> selections = new();

    // With no window around it, a view has selections of its own.
    public static EditorSelections Around(Visual view)
    {
        if (TopLevel.GetTopLevel(view) is not { } window)
            return new EditorSelections();

        if (window.GetValue(InstanceProperty) is { } known)
            return known;

        var made = new EditorSelections();
        window.SetValue(InstanceProperty, made);
        return made;
    }

    public void Keep<TValue, TEdit>(GenericValue<TValue> value, EditSync<TValue, TEdit> sync)
        where TValue : class
        where TEdit : IEditorData =>
        selections.AddOrUpdate(value, new Selection(sync.Selection.ToArray(), sync.PointCount));

    // With another number of points, an index can be another point, so the editor stays as it is.
    public void Restore<TValue, TEdit>(GenericValue<TValue> value, EditSync<TValue, TEdit> sync)
        where TValue : class
        where TEdit : IEditorData
    {
        if (selections.TryGetValue(value, out var kept) && kept.PointCount == sync.PointCount)
            sync.RestoreSelection(kept.Indices);
    }
}
