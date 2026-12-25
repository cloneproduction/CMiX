// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using System.Globalization;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Tree.Badges;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree.Badges;

public class ModulatableToModulatorsConverterTests
{
    private static object? Convert(object? value) =>
        new ModulatableToModulatorsConverter().Convert(value, typeof(IEnumerable), null, CultureInfo.InvariantCulture);

    private static object Create(Type type) =>
        TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);

    [Fact]
    public void Convert_AFilter_GivesTheListOfItsModulators()
    {
        var blur = (Blur)Create(typeof(Blur));

        Assert.Same(blur.ModulatorManager.ManagerData.Items, Convert(blur));
    }

    [Fact]
    public void Convert_ALayer_GivesNoList()
    {
        Assert.Null(Convert(Create(typeof(Layer))));
    }

    [Fact]
    public void Convert_Null_GivesNoList()
    {
        Assert.Null(Convert(null));
    }
}
