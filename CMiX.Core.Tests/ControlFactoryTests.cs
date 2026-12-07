// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Presets;
using CMiX.Core.Texturing.Filters;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests
{
    public class ControlFactoryTests
    {
        [Fact]
        public void Create_Mosaic_HasThePresetNameTiles()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

            var mosaic = Assert.IsType<Mosaic>(factory.Create(typeof(Mosaic)));

            Assert.Equal("Tiles", mosaic.PresetName);
        }

        [Fact]
        public void Create_Blur_HasNoPresetName()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

            var blur = Assert.IsType<Blur>(factory.Create(typeof(Blur)));

            Assert.Null(blur.PresetName);
        }

        [Theory]
        [InlineData(typeof(MosaicModel))]
        [InlineData(typeof(WaveModel))]
        [InlineData(typeof(GradientMapModel))]
        [InlineData(typeof(ColorGradingModel))]
        [InlineData(typeof(DisplaceModel))]
        [InlineData(typeof(KaleidoscopeModel))]
        [InlineData(typeof(EdgeModel))]
        [InlineData(typeof(LensModel))]
        public void Create_EveryTypeWithPresets_EqualsTheFirstPreset(Type modelType)
        {
            var provider = TestServiceProviderFactory.Create();
            var factory = provider.GetRequiredService<ControlFactory>();
            var presets = provider.GetRequiredService<FactoryPresets>();
            var controlType = modelType.Assembly.GetType(modelType.FullName![..^"Model".Length])!;

            var control = factory.Create(controlType);

            Assert.Equal(PresetFingerprint.Of(presets.For(modelType)[0].Model), PresetFingerprint.Of(control.ToModel()));
        }
    }
}
