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
        public void Create_TransformTexture_HasNoPresetName()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

            var transform = Assert.IsType<TransformTexture>(factory.Create(typeof(TransformTexture)));

            Assert.Null(transform.PresetName);
        }

        public static TheoryData<Type> ModelTypesWithPresets()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>();
            return new TheoryData<Type>(presets.ModelTypes);
        }

        [Theory]
        [MemberData(nameof(ModelTypesWithPresets))]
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
