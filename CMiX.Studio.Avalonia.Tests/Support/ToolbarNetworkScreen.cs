// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Views.Shell.Networking;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The bar of the Network panel, with the panel below it.
internal sealed class ToolbarNetworkScreen(TestWindows windows, double panelWidth, IServiceProvider provider)
    : PanelNetworkScreen(windows, panelWidth, provider)
{
    public ToolbarNetwork Bar => Window.GetVisualDescendants().OfType<ToolbarNetwork>().Single();

    public Button SyncButton => SyncStatus.FindControl<Button>("syncButton")!;

    public ContentControl SyncState => SyncStatus.FindControl<ContentControl>("syncState")!;

    private ButtonSyncStatus SyncStatus => Bar.FindControl<ButtonSyncStatus>("syncStatus")!;

    public ItemsControl Problems => Bar.FindControl<ItemsControl>("problems")!;

    public List<Button> ProblemButtons => Problems.GetVisualDescendants().OfType<Button>().ToList();

    public Button ProblemButton(NetworkProblemKind kind) =>
        ProblemButtons.Single(button => button.DataContext is NetworkProblem problem && problem.Kind == kind);
}
