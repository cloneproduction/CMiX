// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Compositing;

// The VL pins IComposable. It must return the own settings of the control.
public class ComposableInterfaceTests
{
    private static ControlFactory CreateFactory() =>
        TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

    [Theory]
    [InlineData(typeof(Layer))]
    [InlineData(typeof(Composition))]
    public void IComposable_OfALayerOrAComposition_GivesItsOwnSettings(Type type)
    {
        var control = CreateFactory().Create(type);
        var composable = (IComposable)control;

        Assert.Same(type.GetProperty("Compositing")!.GetValue(control), composable.Compositing);
        Assert.Same(type.GetProperty("Mask")!.GetValue(control), composable.Mask);
    }

    [Theory]
    [InlineData(typeof(Layer))]
    [InlineData(typeof(Composition))]
    public void Create_ALayerOrAComposition_StartsWithItsSectionsExpanded(Type type)
    {
        var composable = (ComposableBase)CreateFactory().Create(type);

        Assert.True(composable.TextureModifierIsExpanded);
        Assert.True(composable.ModifierIsExpanded);
    }

    [Theory]
    [InlineData(typeof(Layer), 0)]
    [InlineData(typeof(Composition), 1)]
    public void Create_ALayerOrAComposition_StartsOnItsDefaultOutput(Type type, int output)
    {
        var composable = (IComposable)CreateFactory().Create(type);

        Assert.Equal(output, composable.SelectedOutput.Value);
    }
}
