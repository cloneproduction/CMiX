// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Tests.Support
{
    // Keeps each post until the test runs it.
    internal sealed class QueuedSynchronizationContext : SynchronizationContext
    {
        private readonly Queue<(SendOrPostCallback Callback, object State)> _posts = new();

        public int PostCount => _posts.Count;

        public override void Post(SendOrPostCallback d, object state) => _posts.Enqueue((d, state));

        public void RunPosts()
        {
            while (_posts.TryDequeue(out var post))
                post.Callback(post.State);
        }
    }
}
