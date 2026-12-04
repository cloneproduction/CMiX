// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Messages;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core
{
    public abstract class ReceivableControl : ObservableObject
    {
        public bool IsActive { get; private set; }

        public void Activate() => IsActive = true;

        // Applies a message that carries the id of this control. The sync target calls it.
        public virtual void Receive(IMessage message) { }

        // Called by ControlFactory after a default model loads. Most controls have no default.
        public virtual void SetDefaults() { }

        protected void SetId(ref Guid field, Guid value, ControlRegistry registry)
        {
            var old = field;
            field = value;
            registry.Rekey(this, old, value);
        }

        private readonly DepthScope _suppression = new();

        public bool IsSendingSuppressed => _suppression.IsEntered;

        // Stops the network messages and the undo steps of this control until the scope ends.
        // Scopes can nest. Always use it in a using statement.
        public DepthScope SuppressSending() => _suppression.Enter();
    }
}
