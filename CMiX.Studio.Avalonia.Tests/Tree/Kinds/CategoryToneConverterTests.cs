// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Studio.Avalonia.Themes;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Tree.Kinds
{
    public class CategoryToneConverterTests
    {
        [AvaloniaFact]
        public void Convert_AnItemOfAList_GivesTheToneOfItsKindAtDepthZero()
        {
            var item = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(ScaleModifier));

            var brush = new CategoryToneConverter().Convert(item, typeof(IBrush), nameof(ToneRole.KindSelected), CultureInfo.InvariantCulture);

            Assert.Equal(CategoryPalette.FromApplication().For(TreeCategory.Modifier, 0, 0).KindSelected, Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color);
        }
    }
}
