// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Prefabs;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Shaders;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests
{
    // ApplyFrom changes the settings and the modulators of a live filter and keeps the filter.
    public class TextureFilterApplyTests
    {
        private sealed class Scene
        {
            public SetAlpha Live { get; init; } = null!;
            public SetAlphaModel Model { get; init; } = null!;
            public ControlFactory Factory { get; init; } = null!;
            public RecordingMessageSender Sent { get; init; } = null!;
        }

        // A live SetAlpha and the model of a new SetAlpha with Read on Green, no modulator and an empty selector.
        private static Scene SetAlphaAndAModelWithGreen()
        {
            var provider = TestServiceProviderFactory.Create();
            var factory = provider.GetRequiredService<ControlFactory>();
            var live = (SetAlpha)factory.Create(typeof(SetAlpha));
            live.PrefabService.Name.Value = "Live alpha";

            var source = (SetAlpha)factory.Create(typeof(SetAlpha));
            source.Read.Value = Read.Green;
            var model = (SetAlphaModel)source.ToModel();

            var recorder = new RecordingMessageSender();
            provider.GetRequiredService<ControlMessenger>().Register(recorder);
            return new Scene { Live = live, Model = model, Factory = factory, Sent = recorder };
        }

        [Fact]
        public void ApplyFrom_ASetAlphaWithATexture_ChangesReadAndKeepsTheTextureTheIDAndTheName()
        {
            var scene = SetAlphaAndAModelWithGreen();
            var texture = scene.Factory.Create(typeof(Gradient));
            scene.Live.TextureSelector.AddExistingItem(texture);
            var id = scene.Live.ID;

            scene.Live.ApplyFrom(scene.Model);

            Assert.Equal(Read.Green, scene.Live.Read.Value);
            Assert.Same(texture, Assert.Single(scene.Live.TextureSelector.ManagerData.Items));
            Assert.Equal(id, scene.Live.ID);
            Assert.Equal("Live alpha", scene.Live.PrefabService.Name.Value);
        }

        [Fact]
        public void ApplyFrom_AFilterWithABoundLFOAndAModelWithNoModulator_RemovesTheLFOAndUnbindsTheValue()
        {
            var scene = SetAlphaAndAModelWithGreen();
            scene.Live.ModulatorManager.AddItem(typeof(LFOModulator));
            var lfo = (LFOModulator)scene.Live.ModulatorManager.ManagerData.Items[0];
            scene.Live.Opacity.SetModulatorCommand.Execute(new ModulatorOutputSelection(lfo, lfo.Outputs[0]));
            Assert.Same(lfo, scene.Live.Opacity.BoundModulator);

            scene.Live.ApplyFrom(scene.Model);

            Assert.Empty(scene.Live.ModulatorManager.ManagerData.Items);
            Assert.Null(scene.Live.Opacity.ModulatorID);
            Assert.Null(scene.Live.Opacity.BoundModulator);
        }

        [Fact]
        public void ApplyFrom_AFilter_SendsNoRemoveAndNoAddOfTheFilter()
        {
            var scene = SetAlphaAndAModelWithGreen();
            scene.Live.ModulatorManager.AddItem(typeof(LFOModulator));
            var lfo = scene.Live.ModulatorManager.ManagerData.Items[0];

            scene.Live.ApplyFrom(scene.Model);

            Assert.DoesNotContain(scene.Sent.Sent.OfType<MessageRemoveItem>(), m => m.ModelID == scene.Live.ID);
            Assert.DoesNotContain(scene.Sent.Sent.OfType<MessageAddItem>(), m => m.Model.ID == scene.Live.ID);
            Assert.Contains(scene.Sent.Sent.OfType<MessageRemoveItem>(), m => m.ModelID == lfo.ID);
        }
    }
}
