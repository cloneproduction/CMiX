// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests
{
    public class PartFactoryTests
    {
        [Fact]
        public void Value_OfAnItem_SendsItsChange()
        {
            var provider = TestServiceProviderFactory.Create();
            var sender = new RecordingMessageSender();
            provider.GetRequiredService<ControlMessenger>().Register(sender);
            var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));

            blur.Amount.Value += 1f;

            Assert.Single(sender.Sent);
        }

        [Fact]
        public void MakeModulators_OfAnItem_EndWithTheItem()
        {
            var provider = TestServiceProviderFactory.Create();
            var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
            blur.ModulatorManager.AddItem(typeof(RandomModulator));

            blur.Release();

            Assert.Empty(blur.ModulatorManager.ManagerData.Items);
        }

        [Fact]
        public void Make_Twice_GivesTwoParts()
        {
            var parts = TestServiceProviderFactory.Create().GetRequiredService<PartFactory>();

            Assert.NotSame(parts.Make<Blend>(), parts.Make<Blend>());
        }
    }
}
