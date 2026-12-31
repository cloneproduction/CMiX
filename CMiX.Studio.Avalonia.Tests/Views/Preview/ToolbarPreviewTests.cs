// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Preview;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.UI.Entries;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Preview;

// ToolbarPreview: the bar shows only for the choice Preview, and its data is the panel around it.
public class ToolbarPreviewTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static ToolbarPreview[] BarsOf(PanelSide panel) => panel.GetVisualDescendants().OfType<ToolbarPreview>().ToArray();

    [AvaloniaFact]
    public void Choice_FromPreviewToTreeAndBack_GivesTheBarOnlyThePanel()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        var panel = TestServiceProviderFactory.PanelSideAt(window, PanelSidePosition.Left);
        var otherData = new List<object>();

        void OnDataContextChanged(AvaloniaPropertyChangedEventArgs change)
        {
            if (change.Sender is ToolbarPreview && change.NewValue is { } data and not PanelSide)
                otherData.Add(data);
        }

        using var subscription = StyledElement.DataContextProperty.Changed.Subscribe(new DataContextObserver(OnDataContextChanged));

        TestServiceProviderFactory.ShowChoice(viewModel, PanelChoice.Preview, PanelSidePosition.Left);
        Assert.Same(panel, Assert.Single(BarsOf(panel)).DataContext);

        TestServiceProviderFactory.ShowChoice(viewModel, PanelChoice.Tree, PanelSidePosition.Left);
        Assert.Empty(BarsOf(panel));

        TestServiceProviderFactory.ShowChoice(viewModel, PanelChoice.Preview, PanelSidePosition.Left);
        var bar = Assert.Single(BarsOf(panel));
        Assert.Same(panel, bar.DataContext);
        var header = bar.GetVisualDescendants().OfType<EntryContent>().Single(entry => entry.Name == "headerContent");
        Assert.Same(viewModel.PreviewSelection, header.DataContext);
        Assert.Empty(otherData);
    }

    private sealed class DataContextObserver(Action<AvaloniaPropertyChangedEventArgs> onNext) : IObserver<AvaloniaPropertyChangedEventArgs>
    {
        public void OnCompleted()
        {
        }

        public void OnError(Exception error)
        {
        }

        public void OnNext(AvaloniaPropertyChangedEventArgs value) => onNext(value);
    }
}
