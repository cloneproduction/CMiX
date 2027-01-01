// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Assets;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Logs;

// The Studio sends a new error of a .cube file to the footer, also when the card of the filter is not on screen.
public class LutErrorWatcherTests : IDisposable
{
    private const string Identity2 =
        "LUT_3D_SIZE 2\n" +
        "0 0 0\n1 0 0\n0 1 0\n1 1 0\n" +
        "0 0 1\n1 0 1\n0 1 1\n1 1 1\n";

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public async Task AddItemFromModel_AFilterWithAMissingFile_SendsOneError()
    {
        using var folder = TempFolder.Create("lut");
        var missing = folder.PathOf("missing.cube");
        var (provider, _, viewModel) = windows.ShowMainWindow();
        var log = provider.GetRequiredService<Log>();
        var layer = AddLayer(viewModel);
        var model = (ColorEncoderLUTZModel)provider.GetRequiredService<ControlFactory>().Create(typeof(ColorEncoderLUTZ)).ToModel() with
        {
            LutFile = new AssetSelectorModel { FilePath = new GenericValueModel<string>(missing) }
        };

        layer.TextureModifierManager.AddItemFromModel(model);
        await WaitUntil(() => log.Latest is not null);

        var entry = Assert.IsType<LogEntry>(log.Latest);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.StartsWith("The LUT file missing.cube cannot be used: ", entry.Text);
        Assert.Equal(1, entry.Count);
    }

    // The detail of the error comes from the Core and stays English.
    [AvaloniaFact]
    public async Task FilePath_AMissingFileInChinese_NamesTheFileThenTheError()
    {
        using var folder = TempFolder.Create("lut");
        var (provider, _, viewModel) = windows.ShowMainWindow();
        var log = provider.GetRequiredService<Log>();
        var layer = AddLayer(viewModel);
        layer.TextureModifierManager.Edits.AddItem(typeof(ColorEncoderLUTZ));
        var filter = (ColorEncoderLUTZ)layer.TextureModifierManager.ManagerData.Items.Last();

        await LanguageScope.RunInChineseAsync(async () =>
        {
            filter.LutFile.FilePath.Value = folder.PathOf("missing.cube");
            await WaitUntil(() => log.Latest is not null);
        });

        Assert.Equal($"LUT 文件 missing.cube 无法使用：{filter.LutError}", log.Latest?.Text);
    }

    [AvaloniaFact]
    public async Task RemoveItem_AFilter_StopsItsErrors()
    {
        using var folder = TempFolder.Create("lut");
        var (provider, _, viewModel) = windows.ShowMainWindow();
        var log = provider.GetRequiredService<Log>();
        var layer = AddLayer(viewModel);
        layer.TextureModifierManager.Edits.AddItem(typeof(ColorEncoderLUTZ));
        var filter = (ColorEncoderLUTZ)layer.TextureModifierManager.ManagerData.Items.Last();
        filter.LutFile.FilePath.Value = folder.File("good.cube", Identity2);
        await WaitUntil(() => filter.Lut.Size > 0);

        layer.TextureModifierManager.Edits.RemoveItem(filter);
        filter.LutFile.FilePath.Value = folder.File("bad.cube", "LUT_3D_SIZE 129\n");
        await WaitUntil(() => filter.LutError.Length > 0);
        TestServiceProviderFactory.Pump();

        Assert.Null(log.Latest);
    }

    private static Layer AddLayer(Main viewModel)
    {
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        var layers = ((Composition)viewModel.Project.CompositionManager.SelectedItem).LayerManager;
        layers.Edits.AddItem(typeof(Layer));
        return (Layer)layers.SelectedItem;
    }

    // The file is read on a background task, so the test waits for the result.
    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 1000 && !condition(); i++)
            await Task.Delay(10);
        Assert.True(condition());
    }
}
