// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Areas.Tree;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Windows;

// The main view model: the panels of the areas, and Undo and Redo with the start page.
public class MainTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static PanelChoice LeftOf(Main viewModel) => TestServiceProviderFactory.ChoiceAt(viewModel, PanelSidePosition.Left);

    private static PanelChoice RightOf(Main viewModel) => TestServiceProviderFactory.ChoiceAt(viewModel, PanelSidePosition.Right);

    [AvaloniaFact]
    public void Panels_ByDefault_AreTheTreeLeftAndTheInspectorRight()
    {
        var (_, _, viewModel) = windows.ShowMainWindow();

        Assert.Same(PanelChoice.Tree, LeftOf(viewModel));
        Assert.Same(PanelChoice.Inspector, RightOf(viewModel));
    }

    [AvaloniaFact]
    public void Areas_InterfaceStateChanges_RaisesPropertyChanged()
    {
        var (_, _, viewModel) = windows.ShowMainWindow();
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);
        var areas = new AreaTree(new AreaLeaf(PanelChoice.Assets.Key));

        viewModel.Interface.Areas = areas;

        Assert.Contains(nameof(Main.Areas), raised);
        Assert.Same(areas, viewModel.Areas);
    }

    [AvaloniaFact]
    public void UndoAndRedo_WhileTheStartPageIsOpen_AreOffAndKeepTheirSteps()
    {
        var (_, _, viewModel) = windows.ShowMainWindow();
        var compositions = viewModel.Project.CompositionManager;
        compositions.Edits.AddItem(typeof(Composition));
        compositions.Edits.AddItem(typeof(Composition));
        viewModel.UndoCommand.Execute(null);
        var commands = new[] { viewModel.UndoCommand, viewModel.RedoCommand };
        var raised = new List<object?>();
        foreach (var command in commands)
            command.CanExecuteChanged += (sender, _) => raised.Add(sender);

        foreach (var isOpen in new[] { true, false, true, false })
        {
            raised.Clear();
            viewModel.StartPage.ToggleCommand.Execute(null);

            Assert.Equal(isOpen, viewModel.StartPage.IsOpen);
            Assert.Equal(commands, raised);
            Assert.All(commands, command => Assert.Equal(!isOpen, command.CanExecute(null)));
        }
    }
}
