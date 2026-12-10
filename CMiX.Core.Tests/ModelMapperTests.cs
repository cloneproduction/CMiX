// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Transformation;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests
{
    public class ModelMapperTests
    {
        private static ControlFactory CreateFactory() =>
            TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

        [Fact]
        public void Save_OfATransform_HoldsItsIdAndItsValues()
        {
            var transform = (TransformSRT)CreateFactory().Create(typeof(TransformSRT));
            transform.Scale.X.Value = 3f;

            var model = (TransformSRTModel)ModelMapper.Save(transform);

            Assert.Equal(transform.ID, model.ID);
            Assert.Equal(3f, model.Scale.X.Value);
        }

        [Fact]
        public void Save_OfAModifier_HoldsAPlainValue()
        {
            var modifier = (ScaleModifier)CreateFactory().Create(typeof(ScaleModifier));
            modifier.IsExpanded = false;

            Assert.False(((ScaleModifierModel)ModelMapper.Save(modifier)).IsExpanded);
        }

        [Fact]
        public void Load_OfAModulatedValue_FindsItsModulator()
        {
            var source = (ScaleModifier)CreateFactory().Create(typeof(ScaleModifier));
            source.ModulatorManager.AddItem(typeof(LFOModulator));
            source.X.ModulatorID = source.ModulatorManager.SelectedItem.ID;

            var loaded = (ScaleModifier)CreateFactory().Create(ModelMapper.Save(source));

            Assert.NotNull(loaded.X.BoundModulator);
        }

        [Fact]
        public void LoadSettings_OfAFilter_KeepsItsIdItsNameAndItsModulators()
        {
            var factory = CreateFactory();
            var filter = (Displace)factory.Create(typeof(Displace));
            filter.ModulatorManager.AddItem(typeof(LFOModulator));
            var id = filter.ID;
            var name = filter.PrefabService.Name.Value;
            var model = new DisplaceModel { Amount = ModulatableOf(5f), PresetName = "Other" };

            ModelMapper.LoadSettings(filter, model);

            Assert.Equal(5f, filter.Amount.Value);
            Assert.Equal(id, filter.ID);
            Assert.Equal(name, filter.PrefabService.Name.Value);
            Assert.NotEqual("Other", filter.PresetName);
            Assert.Single(filter.ModulatorManager.ManagerData.Items);
        }

        private static Modulation.ModulatableValueModel<float> ModulatableOf(float value) =>
            Modulation.ModulatableValueModel<float>.Of(value);
    }
}
