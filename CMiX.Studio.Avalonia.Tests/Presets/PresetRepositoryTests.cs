// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Presets;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Presets;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Presets
{
    // The factory presets and the user presets of a type in one list.
    public class PresetRepositoryTests : IDisposable
    {
        private readonly TempFolder root = TempFolder.Create("presets");
        private readonly PresetFiles files;
        private readonly PresetRepository presets;
        private readonly Mosaic mosaic;

        public PresetRepositoryTests()
        {
            var provider = TestServiceProviderFactory.Create();
            files = new PresetFiles(root.Path);
            presets = new PresetRepository(provider.GetRequiredService<FactoryPresets>(), files);
            mosaic = (Mosaic)provider.GetRequiredService<ControlFactory>().Create(typeof(Mosaic));
        }

        public void Dispose() => root.Dispose();

        [Fact]
        public void For_WithAUserPreset_GivesTheFactoryAndTheUserPresetsByName()
        {
            files.Write(mosaic.ToModel(), "Mine");

            var names = presets.For(typeof(MosaicModel)).Select(preset => preset.Name).ToList();

            Assert.Equal(19, names.Count);
            Assert.Contains("Mine", names);
            Assert.Contains("Dots", names);
            Assert.Equal(names.OrderBy(name => name, StringComparer.OrdinalIgnoreCase), names);
        }

        [Theory]
        [InlineData("dots", "Dots")]
        [InlineData("MINE", "Mine")]
        public void Find_InAnotherCase_GivesThePreset(string name, string expected)
        {
            files.Write(mosaic.ToModel(), "Mine");

            Assert.Equal(expected, presets.Find(typeof(MosaicModel), name)!.Name);
        }

        [Fact]
        public void For_AUserFileWithTheNameOfAFactoryPreset_GivesTheFactoryPresetAndKeepsTheFile()
        {
            files.Write(mosaic.ToModel(), "dots");

            var preset = Assert.Single(presets.For(typeof(MosaicModel)),
                preset => string.Equals(preset.Name, "dots", StringComparison.OrdinalIgnoreCase));

            Assert.Equal("Dots", preset.Name);
            Assert.True(presets.IsFactory(preset));
            Assert.True(File.Exists(Path.Combine(root.Path, nameof(MosaicModel), "dots.json")));
        }

        [Fact]
        public void IsFactory_OfAFactoryAndAUserPreset_IsTrueOnlyForTheFactoryPreset()
        {
            files.Write(mosaic.ToModel(), "Mine");

            Assert.True(presets.IsFactory(presets.Find(typeof(MosaicModel), "Dots")!));
            Assert.False(presets.IsFactory(presets.Find(typeof(MosaicModel), "Mine")!));
        }

        [Fact]
        public void TrySave_AfterARead_RaisesChangedAndTheNextForHoldsThePreset()
        {
            Assert.Null(presets.Find(typeof(MosaicModel), "Mine"));
            var raised = 0;
            presets.Changed += () => raised++;

            presets.TrySave(mosaic.ToModel(), "Mine");

            Assert.Equal(1, raised);
            Assert.Contains(presets.For(typeof(MosaicModel)), preset => preset.Name == "Mine");
        }

        [Fact]
        public void TrySave_WhileAnotherPresetFileIsInUse_KeepsBothPresets()
        {
            presets.TrySave(mosaic.ToModel(), "Mine");
            using var inUse = File.Open(Path.Combine(root.Path, nameof(MosaicModel), "Mine.json"), FileMode.Open, FileAccess.Read, FileShare.None);

            presets.TrySave(mosaic.ToModel(), "Yours");

            Assert.NotNull(presets.Find(typeof(MosaicModel), "Mine"));
            Assert.NotNull(presets.Find(typeof(MosaicModel), "Yours"));
        }

        [Fact]
        public void TryRemove_OfAUserPreset_RaisesChangedAndTheNextForDropsThePreset()
        {
            presets.TrySave(mosaic.ToModel(), "Mine");
            var mine = presets.Find(typeof(MosaicModel), "Mine")!;
            var raised = 0;
            presets.Changed += () => raised++;

            presets.TryRemove(mine);

            Assert.Equal(1, raised);
            Assert.DoesNotContain(presets.For(typeof(MosaicModel)), preset => preset.Name == "Mine");
        }
    }
}
