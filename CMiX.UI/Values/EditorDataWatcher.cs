// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;

namespace CMiX.UI.Values;

// Calls the handler of an Editor control when the watched data changes. It watches one data at a time.
internal sealed class EditorDataWatcher
{
    private readonly EventHandler _handler;
    private IEditorData? _data;

    public EditorDataWatcher(EventHandler handler)
    {
        _handler = handler;
    }

    // Null stops the watch.
    public void Watch(IEditorData? data)
    {
        if (ReferenceEquals(_data, data))
            return;

        if (_data is not null)
            _data.Changed -= _handler;
        _data = data;
        if (_data is not null)
            _data.Changed += _handler;
    }
}
