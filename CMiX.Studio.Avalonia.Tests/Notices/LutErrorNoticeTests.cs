// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Notices;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Windows;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Notices
{
    // The Studio sends a new error of a .cube file to the footer, also when the card of the filter is not on screen.
    public class LutErrorNoticeTests : IDisposable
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
            var notices = provider.GetRequiredService<NoticeLog>();
            var layer = AddLayer(viewModel);
            var model = (ColorEncoderLUTZModel)provider.GetRequiredService<ControlFactory>().Create(typeof(ColorEncoderLUTZ)).ToModel() with
            {
                LutFile = new AssetSelectorModel { FilePath = new GenericValueModel<string>(missing) }
            };

            layer.TextureModifierManager.AddItemFromModel(model);
            await WaitUntil(() => notices.Latest is not null);

            var notice = Assert.IsType<Notice>(notices.Latest);
            Assert.Equal(NoticeLevel.Error, notice.Level);
            Assert.StartsWith("LUT: missing.cube: ", notice.Text);
            Assert.Equal(1, notice.Count);
        }

        [AvaloniaFact]
        public async Task RemoveItem_AFilter_StopsItsErrors()
        {
            using var folder = TempFolder.Create("lut");
            var (provider, _, viewModel) = windows.ShowMainWindow();
            var notices = provider.GetRequiredService<NoticeLog>();
            var layer = AddLayer(viewModel);
            layer.TextureModifierManager.AddItem(typeof(ColorEncoderLUTZ));
            var filter = (ColorEncoderLUTZ)layer.TextureModifierManager.ManagerData.Items.Last();
            filter.LutFile.FilePath.Value = folder.File("good.cube", Identity2);
            await WaitUntil(() => filter.Lut.Size > 0);

            layer.TextureModifierManager.RemoveItem(filter);
            filter.LutFile.FilePath.Value = folder.File("bad.cube", "LUT_3D_SIZE 129\n");
            await WaitUntil(() => filter.LutError.Length > 0);
            TestServiceProviderFactory.Pump();

            Assert.Null(notices.Latest);
        }

        private static Layer AddLayer(Main viewModel)
        {
            viewModel.Project.CompositionManager.AddItem(typeof(Composition));
            var layers = ((Composition)viewModel.Project.CompositionManager.SelectedItem).LayerManager;
            layers.AddItem(typeof(Layer));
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
}
