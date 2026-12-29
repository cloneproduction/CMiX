// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The bar of the Network panel at its place in a real side panel, with the panel below it.
internal sealed class ToolbarNetworkScreen(TestWindows windows, double panelWidth, IServiceProvider provider)
    : PanelNetworkScreen(windows, panelWidth, provider, scroll => SideWith(scroll, provider))
{
    public ToolbarNetwork Bar => Window.GetVisualDescendants().OfType<ToolbarNetwork>().Single();

    public Button SyncButton => Bar.FindControl<Button>("syncButton")!;

    public ContentControl SyncState => Bar.FindControl<ContentControl>("syncState")!;

    public Button ConnectionButton => Bar.FindControl<Button>("connectionButton")!;

    public ItemsControl Problems => Bar.FindControl<ItemsControl>("problems")!;

    public List<Button> ProblemButtons => Problems.GetVisualDescendants().OfType<Button>().ToList();

    public Button ProblemButton(NetworkProblemKind kind) =>
        ProblemButtons.Single(button => button.DataContext is NetworkProblem problem && problem.Kind == kind);

    private static PanelSide SideWith(ScrollViewer scroll, IServiceProvider provider)
    {
        var side = new PanelSide { Context = provider.GetRequiredService<Main>() };
        var status = provider.GetRequiredService<NetworkStatus>();
        side.FindControl<ContentControl>("barTools")!.DataTemplates
            .Insert(0, new FuncDataTemplate<NetworkPanelChoice>((_, _) => new ToolbarNetwork { DataContext = status }));
        side.FindControl<ContentControl>("content")!.DataTemplates.Insert(0, new FuncDataTemplate<NetworkPanelChoice>((_, _) => scroll));
        side.Choice = PanelChoice.Network;
        return side;
    }
}
