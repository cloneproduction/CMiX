// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Prefabs;

public class TargetPlaceTests
{
    private static PrefabManager CreateList() => TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();

    private static PrefabManager CreateListWithAnItem()
    {
        var list = CreateList();
        list.Edits.AddItem(typeof(Entity));
        return list;
    }

    [Fact]
    public void Of_AnItemOutsideTheList_GivesNoPlace()
    {
        var list = CreateListWithAnItem();

        Assert.Null(TargetPlace.Of(CreateList(), list.ManagerData.Items[0]));
        Assert.Null(TargetPlace.Of(list, null));
    }

    [Fact]
    public void Reached_AnItemOfAnotherList_GivesAPlaceInThisList()
    {
        var list = CreateListWithAnItem();
        var other = CreateListWithAnItem().ManagerData.Items[0];

        var place = Assert.IsType<TargetPlace>(TargetPlace.Reached(list, other));

        Assert.Same(list, place.List);
        Assert.Same(other, place.Item);
    }
}
