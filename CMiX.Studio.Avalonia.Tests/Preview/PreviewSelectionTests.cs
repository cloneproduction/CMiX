// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Preview;

// The Studio writes the selected item of the tree to the preview item of the project.
public class PreviewSelectionTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void RemoveItem_ThePinnedPreviewItem_ClearsIt()
    {
        var screen = TreeMainScreen.Show(windows, layers: 2);
        var selection = screen.ViewModel.PreviewSelection;
        var preview = screen.ViewModel.Project.PreviewItem;
        screen.Tree.SelectedNode = screen.LayerNode(0);
        TestServiceProviderFactory.Pump();
        selection.IsPinned = true;
        Assert.Same(screen.Layer(0), selection.Item);

        screen.Composition.LayerManager.RemoveItem(screen.Layer(0));
        TestServiceProviderFactory.Pump();

        Assert.Equal(Guid.Empty, preview.Value);
        Assert.Null(selection.Item);

        screen.Composition.LayerManager.RemoveItem(screen.Layer(0));
        TestServiceProviderFactory.Pump();

        Assert.Equal(Guid.Empty, preview.Value);
        Assert.Null(selection.Item);
    }
}
