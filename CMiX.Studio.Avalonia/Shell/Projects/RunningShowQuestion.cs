// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Threading.Tasks;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Prompts;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// Asks before a change of the project reaches the engines.
public sealed class RunningShowQuestion
{
    private readonly SyncPeer peer;
    private readonly EngineList engines;
    private readonly IRunningShowPrompt prompt;

    public RunningShowQuestion(SyncPeer peer, NetworkStatus networkStatus, IRunningShowPrompt prompt)
    {
        this.peer = peer;
        engines = networkStatus.Engines;
        this.prompt = prompt;
    }

    // A peer stays joined in an outage, and its push runs at the reconnect.
    private bool CanReachEngines =>
        peer.IsJoined || peer.Phase is SyncPhase.Checking or SyncPhase.Joining or SyncPhase.Pushing;

    // True: no engine can show the change, or the user agrees. An unknown number of engines asks too.
    public async Task<bool> ConfirmAsync(string question, string action)
    {
        if (!CanReachEngines || engines.RunningCount == 0)
            return true;

        return await prompt.AskAsync(question, action);
    }
}
