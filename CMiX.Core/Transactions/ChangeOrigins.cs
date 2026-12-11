// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Transactions
{
    public sealed class ChangeOrigins
    {
        // The last scope is the top of the stack.
        private readonly List<Scope> _scopes = new();

        public ChangeOrigin Current
        {
            get
            {
                if (_scopes.Count == 0)
                    return ChangeOrigin.User;

                return _scopes[^1].Origin;
            }
        }

        public bool RecordsUndo => Current == ChangeOrigin.User;

        public bool SendsMessages => Current is ChangeOrigin.User or ChangeOrigin.History;

        public IDisposable Enter(ChangeOrigin origin)
        {
            var scope = new Scope(this, origin);
            _scopes.Add(scope);
            return scope;
        }

        private sealed class Scope : IDisposable
        {
            private readonly ChangeOrigins _origins;

            public Scope(ChangeOrigins origins, ChangeOrigin origin)
            {
                _origins = origins;
                Origin = origin;
            }

            public ChangeOrigin Origin { get; }

            public void Dispose() => _origins._scopes.Remove(this);
        }
    }
}
