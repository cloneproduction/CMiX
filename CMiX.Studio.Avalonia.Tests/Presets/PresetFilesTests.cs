// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Presets;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Presets;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Windows;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Presets
{
    // The user presets are JSON files in <root>\<ModelName>\<PresetName>.json.
    public class PresetFilesTests
    {
        private static PresetFiles FilesIn(TempFolder root, IServiceProvider provider) =>
            new(root.Path, provider.GetRequiredService<FactoryPresets>());

        private static Mosaic MosaicFrom(IServiceProvider provider) =>
            (Mosaic)provider.GetRequiredService<ControlFactory>().Create(typeof(Mosaic));

        [Fact]
        public void For_AnEmptyRoot_GivesNoPreset()
        {
            using var root = TempFolder.Create("presets");
            var files = FilesIn(root, TestServiceProviderFactory.Create());

            Assert.Empty(files.For(typeof(MosaicModel)));
        }

        [Fact]
        public void Save_ThenFor_GivesThePresetWithTheNameAndThePins()
        {
            using var root = TempFolder.Create("presets");
            var provider = TestServiceProviderFactory.Create();
            var mosaic = MosaicFrom(provider);
            mosaic.Roundness.Value = 1f;

            FilesIn(root, provider).Save(mosaic, "Round");

            var preset = Assert.Single(FilesIn(root, provider).For(typeof(MosaicModel)));
            Assert.Equal("Round", preset.Name);
            var model = Assert.IsType<MosaicModel>(preset.Model);
            Assert.Equal(1f, model.Roundness.Value.Value);
            Assert.Equal("Round", model.PresetName);
            var folder = Path.Combine(root.Path, nameof(MosaicModel));
            Assert.True(File.Exists(Path.Combine(folder, "Round.json")));
            Assert.Empty(Directory.GetFiles(folder, "*.tmp"));
        }

        [Fact]
        public void Save_WithTheSameName_Overwrites()
        {
            using var root = TempFolder.Create("presets");
            var provider = TestServiceProviderFactory.Create();
            var files = FilesIn(root, provider);
            var mosaic = MosaicFrom(provider);

            files.Save(mosaic, "Round");
            mosaic.Roundness.Value = 1f;
            files.Save(mosaic, "Round");

            var cached = Assert.Single(files.For(typeof(MosaicModel)));
            Assert.Equal(1f, ((MosaicModel)cached.Model).Roundness.Value.Value);
            var read = Assert.Single(FilesIn(root, provider).For(typeof(MosaicModel)));
            Assert.Equal(1f, ((MosaicModel)read.Model).Roundness.Value.Value);
        }

        [Fact]
        public void Save_WithAPathCharacter_Throws()
        {
            using var root = TempFolder.Create("presets");
            var provider = TestServiceProviderFactory.Create();

            Assert.Throws<ArgumentException>(() => FilesIn(root, provider).Save(MosaicFrom(provider), "a/b"));
        }

        [Fact]
        public void IsFree_OfAFactoryName_IsFalse()
        {
            using var root = TempFolder.Create("presets");
            var files = FilesIn(root, TestServiceProviderFactory.Create());

            Assert.False(files.IsFree(typeof(MosaicModel), "Dots"));
            Assert.False(files.IsFree(typeof(MosaicModel), "dots"));
            Assert.True(files.IsFree(typeof(MosaicModel), "Round"));
        }

        [Fact]
        public void IsFree_OfAUserName_IsFalseInEveryCase()
        {
            using var root = TempFolder.Create("presets");
            var provider = TestServiceProviderFactory.Create();
            var files = FilesIn(root, provider);

            files.Save(MosaicFrom(provider), "Round");

            Assert.False(files.IsFree(typeof(MosaicModel), "Round"));
            Assert.False(files.IsFree(typeof(MosaicModel), "ROUND"));
            Assert.True(files.IsFree(typeof(MosaicModel), "Square"));
        }

        [Fact]
        public void Remove_ThenFor_GivesNoPreset()
        {
            using var root = TempFolder.Create("presets");
            var provider = TestServiceProviderFactory.Create();
            var files = FilesIn(root, provider);
            var preset = files.Save(MosaicFrom(provider), "Round");

            files.Remove(preset, typeof(MosaicModel));

            Assert.Empty(files.For(typeof(MosaicModel)));
            Assert.Empty(FilesIn(root, provider).For(typeof(MosaicModel)));
        }

        [Fact]
        public void For_AFileThatDoesNotParse_SkipsIt()
        {
            using var root = TempFolder.Create("presets");
            var provider = TestServiceProviderFactory.Create();
            FilesIn(root, provider).Save(MosaicFrom(provider), "Round");
            root.File(Path.Combine(nameof(MosaicModel), "Broken.json"), "{");

            var preset = Assert.Single(FilesIn(root, provider).For(typeof(MosaicModel)));
            Assert.Equal("Round", preset.Name);
        }

        [Fact]
        public void For_AFileWithTheNameOfAFactoryPreset_SkipsIt()
        {
            using var root = TempFolder.Create("presets");
            var provider = TestServiceProviderFactory.Create();
            var echo = provider.GetRequiredService<ControlFactory>().Create(typeof(Echo));
            FilesIn(root, provider).Save(echo, "Echo");

            var files = FilesIn(root, provider);

            Assert.Empty(files.For(typeof(EchoModel)));
            Assert.False(files.IsFree(typeof(EchoModel), "Echo"));
            Assert.True(File.Exists(Path.Combine(root.Path, nameof(EchoModel), "Echo.json")));
        }

        [Fact]
        public void AddCMiXStudio_WithThePaths_RegistersPresetFiles()
        {
            var provider = TestServiceProviderFactory.Create();

            Assert.NotNull(provider.GetRequiredService<PresetFiles>());
            Assert.NotNull(provider.GetRequiredService<WindowContext>());
        }
    }
}
