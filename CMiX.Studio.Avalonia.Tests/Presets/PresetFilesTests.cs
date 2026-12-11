// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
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
        private static Mosaic NewMosaic() =>
            (Mosaic)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Mosaic));

        [Fact]
        public void Read_AnEmptyRoot_GivesNoPreset()
        {
            using var root = TempFolder.Create("presets");

            Assert.Empty(new PresetFiles(root.Path).Read(typeof(MosaicModel)));
        }

        [Fact]
        public void Write_ThenRead_GivesThePresetWithTheNameAndThePins()
        {
            using var root = TempFolder.Create("presets");
            var files = new PresetFiles(root.Path);
            var mosaic = NewMosaic();
            mosaic.Roundness.Value = 1f;

            files.Write(mosaic.ToModel(), "Round");

            var preset = Assert.Single(files.Read(typeof(MosaicModel)));
            Assert.Equal("Round", preset.Name);
            var model = Assert.IsType<MosaicModel>(preset.Model);
            Assert.Equal(1f, model.Roundness.Value.Value);
            Assert.Equal("Round", model.PresetName);
            Assert.True(File.Exists(Path.Combine(root.Path, nameof(MosaicModel), "Round.json")));
        }

        [Fact]
        public void Write_WithTheSameName_Overwrites()
        {
            using var root = TempFolder.Create("presets");
            var files = new PresetFiles(root.Path);
            var mosaic = NewMosaic();

            files.Write(mosaic.ToModel(), "Round");
            mosaic.Roundness.Value = 1f;
            files.Write(mosaic.ToModel(), "Round");

            var preset = Assert.Single(files.Read(typeof(MosaicModel)));
            Assert.Equal(1f, ((MosaicModel)preset.Model).Roundness.Value.Value);
        }

        // A lock on the temporary file stands for a write that stops in the middle.
        [Fact]
        public void Write_ThatStops_LeavesNoHalfFile()
        {
            using var root = TempFolder.Create("presets");
            var files = new PresetFiles(root.Path);
            var path = Path.Combine(root.Path, nameof(MosaicModel), "Round.json");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var inUse = File.Open(path + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None);

            Assert.Throws<IOException>(() => files.Write(NewMosaic().ToModel(), "Round"));

            Assert.False(files.Exists(typeof(MosaicModel), "Round"));
        }

        [Fact]
        public void Remove_ThenRead_GivesNoPreset()
        {
            using var root = TempFolder.Create("presets");
            var files = new PresetFiles(root.Path);
            files.Write(NewMosaic().ToModel(), "Round");

            files.Remove(Assert.Single(files.Read(typeof(MosaicModel))));

            Assert.Empty(files.Read(typeof(MosaicModel)));
        }

        [Fact]
        public void Read_AFileThatDoesNotParse_SkipsIt()
        {
            using var root = TempFolder.Create("presets");
            var files = new PresetFiles(root.Path);
            files.Write(NewMosaic().ToModel(), "Round");
            root.File(Path.Combine(nameof(MosaicModel), "Broken.json"), "{");

            var preset = Assert.Single(files.Read(typeof(MosaicModel)));
            Assert.Equal("Round", preset.Name);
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
