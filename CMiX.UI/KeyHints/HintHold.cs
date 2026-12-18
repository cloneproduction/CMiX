// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;

namespace CMiX.UI.KeyHints
{
    // One hold of the key hints of a window by the owner of a temporary mode or of an open popup. Dispose releases it.
    public sealed class HintHold : IDisposable
    {
        private readonly KeyHintPointer pointer;

        internal HintHold(KeyHintPointer pointer, Control owner, HoldKind kind)
        {
            this.pointer = pointer;
            Owner = owner;
            Kind = kind;
        }

        public Control Owner { get; }

        public HoldKind Kind { get; }

        public void Dispose() => pointer.Release(this);
    }
}
