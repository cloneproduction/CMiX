// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Drag;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Editing
{
    public class PrefabManagerToReorderTargetConverterTests
    {
        private static object? Convert(object? value) =>
            new PrefabManagerToReorderTargetConverter().Convert(value, typeof(IReorderTarget), null, CultureInfo.InvariantCulture);

        [Fact]
        public void Convert_AList_GivesATargetThatMovesItsItems()
        {
            var manager = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
            manager.AddItem(typeof(TouchBlob));
            manager.AddItem(typeof(TouchBlob));
            var first = manager.ManagerData.Items[0];

            var target = Assert.IsType<ManagerReorder>(Convert(manager));
            target.Dropped(0, 2);

            Assert.Same(first, manager.ManagerData.Items[1]);
        }

        [Fact]
        public void Convert_AListTwice_GivesEachViewItsOwnTarget()
        {
            var manager = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();

            Assert.NotSame(Convert(manager), Convert(manager));
        }

        [Fact]
        public void Convert_AModulator_GivesNoTarget()
        {
            var modulator = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(BeatStepModulator));

            Assert.Null(Convert(modulator));
        }

        [Fact]
        public void Convert_Null_GivesNoTarget()
        {
            Assert.Null(Convert(null));
        }
    }
}
