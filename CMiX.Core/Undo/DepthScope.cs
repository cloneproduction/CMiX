// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Undo
{
    // Counts the open scopes of one owner. Enter opens a scope, Dispose closes it. Scopes can nest.
    public sealed class DepthScope : IDisposable
    {
        private int _depth;

        public bool IsEntered => Volatile.Read(ref _depth) > 0;

        public DepthScope Enter()
        {
            Interlocked.Increment(ref _depth);
            return this;
        }

        public void Dispose()
        {
            int depth;
            do
                depth = Volatile.Read(ref _depth);
            while (depth > 0 && Interlocked.CompareExchange(ref _depth, depth - 1, depth) != depth);
        }
    }
}
