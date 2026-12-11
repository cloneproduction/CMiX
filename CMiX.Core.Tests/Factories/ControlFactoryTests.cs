// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Presets;
using CMiX.Core.Texturing.Filters;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Presets;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Factories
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
        public void Create_Echo_HasThePresetNameEcho()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

            var echo = Assert.IsType<Echo>(factory.Create(typeof(Echo)));

            Assert.Equal("Echo", echo.PresetName);
        }

        [Theory]
        [MemberData(nameof(FactoryPresetsTests.ModelTypesOfEveryFilter), MemberType = typeof(FactoryPresetsTests))]
        public void Create_EveryTypeWithPresets_EqualsTheFirstPreset(Type modelType)
        {
            var provider = TestServiceProviderFactory.Create();
            var factory = provider.GetRequiredService<ControlFactory>();
            var presets = provider.GetRequiredService<FactoryPresets>();
            var controlType = modelType.Assembly.GetType(modelType.FullName![..^"Model".Length])!;

            var control = factory.Create(controlType);

            Assert.Equal(PresetFingerprint.Of(presets.For(modelType)[0].Model), PresetFingerprint.Of(control.ToModel()));
        }

        [Theory]
        [MemberData(nameof(ControlRoundTripTests.Types), MemberType = typeof(ControlRoundTripTests))]
        public void Create_EveryType_LabelsEveryModulatableValue(Type type)
        {
            var control = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);

            var unlabeled = ValueWalker.CollectLabels(control).Where(entry => string.IsNullOrEmpty(entry.Value)).Select(entry => entry.Key);

            Assert.Empty(unlabeled);
        }
    }
}
