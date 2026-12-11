// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;

namespace CMiX.Core.Tests.Support
{
    // Writes each call into a SyncTrace, then records it as RecordingSyncTarget does.
    public sealed class TracingSyncTarget : ISyncTarget
    {
        private readonly SyncTrace _trace;

        public TracingSyncTarget(SyncTrace trace) => _trace = trace;

        public RecordingSyncTarget Inner { get; } = new();

        public ProjectModel Capture()
        {
            _trace.Add("target Capture");
            return Inner.Capture();
        }

        public void ApplySnapshot(ProjectModel model)
        {
            _trace.Add("target ApplySnapshot");
            Inner.ApplySnapshot(model);
        }

        public void Apply(IMessage message)
        {
            _trace.Add($"target Apply {message.GetType().Name}");
            Inner.Apply(message);
        }
    }
}
