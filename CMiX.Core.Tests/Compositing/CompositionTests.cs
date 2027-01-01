// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Compositing;

public class CompositionTests
{
    [Fact]
    public void FromModel_ANestedGroup_KeepsOutputZero()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var model = new CompositionModel { SelectedOutput = new(0) };

        var composition = (Composition)factory.Create(model);
        Assert.Equal(0, composition.SelectedOutput.Value);

        composition.FromModel(composition.ToModel());
        Assert.Equal(0, composition.SelectedOutput.Value);
    }

    [Fact]
    public void FromModel_FiltersOfTheGroup_GoToTheTopOfTheStack()
    {
        var old = (Composition)NewFactory().Create(typeof(Composition));
        var front = Add<Layer>(old.LayerManager);
        var back = Add<Layer>(old.LayerManager);
        var first = Add<Blur>(old.TextureModifierManager);
        var second = Add<Mosaic>(old.TextureModifierManager);
        first.Name.Value = "Runs first";
        second.Hidden.Value = true;

        var loaded = (Composition)NewFactory().Create(old.ToModel());

        Guid[] stack = [second.ID, first.ID, front.ID, back.ID];
        Assert.Equal(stack, IdsOf(loaded.LayerManager));
        Assert.Empty(loaded.TextureModifierManager.ManagerData.Items);
        var loadedFirst = (Blur)loaded.LayerManager.ManagerData.Items[1];
        Assert.Equal("Runs first", loadedFirst.Name.Value);
        Assert.True(((Mosaic)loaded.LayerManager.ManagerData.Items[0]).Hidden.Value);

        var again = (Composition)NewFactory().Create(loaded.ToModel());

        Assert.Equal(stack, IdsOf(again.LayerManager));
        Assert.Empty(again.TextureModifierManager.ManagerData.Items);
    }

    private static ControlFactory NewFactory() =>
        TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

    private static T Add<T>(PrefabManager list)
    {
        list.Edits.AddItem(typeof(T));
        return (T)list.SelectedItem;
    }

    private static Guid[] IdsOf(PrefabManager list) => list.ManagerData.Items.Select(item => item.ID).ToArray();
}
