// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using AssetManager = CMiX.Core.Assets.AssetManager;

namespace CMiX.Studio.Avalonia.Tests.Views.Assets;

public class AssetManagerTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static List<string> ClosedSections(AssetManager assetManager)
    {
        var closed = new List<string>();
        if (!assetManager.ImagesIsExpanded)
            closed.Add("Images");
        if (!assetManager.VideosIsExpanded)
            closed.Add("Videos");
        if (!assetManager.GeometriesIsExpanded)
            closed.Add("Geometries");
        if (!assetManager.ImageSequencesIsExpanded)
            closed.Add("Image Sequences");
        if (!assetManager.LutsIsExpanded)
            closed.Add("LUTs");
        return closed;
    }

    [AvaloniaTheory]
    [InlineData("Images")]
    [InlineData("Videos")]
    [InlineData("Geometries")]
    [InlineData("Image Sequences")]
    [InlineData("LUTs")]
    public void IsExpanded_CloseAndOpenASection_WritesTheStateToTheAssetManager(string header)
    {
        var assetManager = TestServiceProviderFactory.Create().GetRequiredService<AssetManager>();
        var view = new CMiX.Studio.Avalonia.Views.AssetManager { DataContext = assetManager };
        windows.Add(new Window { Content = view, Width = 400, Height = 800 }).Show();
        Dispatcher.UIThread.RunJobs();
        var section = view.GetVisualDescendants().OfType<ExpanderIndented>().Single(e => Equals(e.Header, header));
        Assert.True(section.IsExpanded);

        section.IsExpanded = false;
        Assert.Equal([header], ClosedSections(assetManager));

        section.IsExpanded = true;
        Assert.Empty(ClosedSections(assetManager));
    }
}
