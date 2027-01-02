// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Studio.Avalonia.Language;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// Finds the problems of the network: the sync error, the engines that do not follow, and the primary.
internal sealed class NetworkProblems
{
    private readonly SyncPeer peer;
    private readonly EngineList engines;
    private readonly NetworkProblem syncError = new(NetworkProblemKind.SyncError);
    private readonly NetworkProblem lost = new(NetworkProblemKind.Lost);
    private readonly NetworkProblem frozen = new(NetworkProblemKind.Frozen);
    private readonly NetworkProblem late = new(NetworkProblemKind.Late);
    private readonly NetworkProblem otherVersion = new(NetworkProblemKind.OtherVersion);
    private readonly NetworkProblem primary = new(NetworkProblemKind.Primary);

    public NetworkProblems(SyncPeer peer, EngineList engines)
    {
        this.peer = peer;
        this.engines = engines;
    }

    // In the order of their kinds. A problem that stays is the same object.
    public ObservableCollection<NetworkProblem> Items { get; } = [];

    public void Show()
    {
        if (HasSyncError())
            Show(syncError, UiText.Of("Sync error"));
        else
            Items.Remove(syncError);

        ShowEngines(lost, EngineState.Lost);
        ShowEngines(frozen, EngineState.Frozen);
        ShowEngines(late, EngineState.Late);
        ShowEngines(otherVersion, EngineState.OtherVersion);
        ShowPrimary();
    }

    // The sync state says these two already: the lost connection and the older data.
    private bool HasSyncError()
    {
        if (string.IsNullOrEmpty(peer.ErrorMessage) || peer.Phase == SyncPhase.Reconnecting)
            return false;

        return peer.ErrorMessage != SyncPhaseText.OlderStoreOfWriter;
    }

    private void ShowEngines(NetworkProblem problem, EngineState state)
    {
        var rows = RowsOf(state);
        if (rows.Count == 0)
        {
            Items.Remove(problem);
            return;
        }

        var count = CountTextOf(state, rows.Count);
        var text = count;
        if (rows.Count == 1)
            text = $"{count}: {rows[0].ShownName}";

        Show(problem, text, count, rows[0]);
    }

    // In the order of the panel: the primary, then the others.
    private List<EngineRow> RowsOf(EngineState state)
    {
        var rows = engines.Slots.Others.Where(row => row.State == state).ToList();
        if (engines.Primary is { } first && first.State == state)
            rows.Insert(0, first);

        return rows;
    }

    private static string CountTextOf(EngineState state, int count) => state switch
    {
        EngineState.Lost => UiText.Format("{0} lost", count),
        EngineState.Frozen => UiText.Format("{0} frozen", count),
        EngineState.Late => UiText.Format("{0} late", count),
        EngineState.OtherVersion => UiText.Format("{0} other version", count),
        _ => throw new ArgumentOutOfRangeException(nameof(state))
    };

    // With no engine that runs, nothing says who should be primary.
    private void ShowPrimary()
    {
        if (engines.RunningCount is not > 0 || engines.PrimaryCount == 1)
        {
            Items.Remove(primary);
            return;
        }

        if (engines.IsPrimaryMissing)
            Show(primary, UiText.Of("No primary"));
        else
            ShowPrimaries();
    }

    // A show has one primary, so the user must know which engines to correct.
    private void ShowPrimaries()
    {
        var count = UiText.Format("{0} primaries", engines.PrimaryCount);
        var names = string.Join(", ", engines.Primaries.Select(row => row.ShownName));
        Show(primary, $"{count}: {names}", count, engines.Primary);
    }

    private void Show(NetworkProblem problem, string text) => Show(problem, text, text, null);

    private void Show(NetworkProblem problem, string text, string shortText, EngineRow? target)
    {
        problem.Text = text;
        problem.ShortText = shortText;
        problem.Target = target;
        if (!Items.Contains(problem))
            Items.Insert(Items.Count(shown => shown.Kind < problem.Kind), problem);
    }
}
