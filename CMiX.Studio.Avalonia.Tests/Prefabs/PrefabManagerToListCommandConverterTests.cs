// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Prefabs;

public class PrefabManagerToListCommandConverterTests
{
    private readonly PrefabManagerToListCommandConverter converter = new();

    private object? Convert(object? value, object? action) =>
        converter.Convert(value, typeof(ICommand), action, CultureInfo.InvariantCulture);

    [Fact]
    public void Convert_AListTwice_GivesTheSameCommand()
    {
        var list = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();

        var command = Assert.IsAssignableFrom<ICommand>(Convert(list, ListAction.RemoveItem));

        Assert.Same(command, Convert(list, ListAction.RemoveItem));
    }

    [Fact]
    public void Convert_TwoLists_GivesTwoCommands()
    {
        var provider = TestServiceProviderFactory.Create();
        var first = provider.GetRequiredService<PrefabManager>();
        var second = provider.GetRequiredService<PrefabManager>();

        Assert.NotSame(Convert(first, ListAction.RemoveItem), Convert(second, ListAction.RemoveItem));
    }

    [Fact]
    public void Convert_Null_GivesNoCommand()
    {
        Assert.Null(Convert(null, ListAction.RemoveItem));
    }

    [Fact]
    public void Convert_AModulator_GivesNoCommand()
    {
        var modulator = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(StepModulator));

        Assert.Null(Convert(modulator, ListAction.RemoveItem));
    }

    [Fact]
    public void Convert_AListWithoutAnAction_GivesNoCommand()
    {
        var list = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();

        Assert.Null(Convert(list, null));
    }

    [Fact]
    public void Convert_AListThatNoOneHolds_LetsTheListLeaveTheMemory()
    {
        var provider = TestServiceProviderFactory.Create();

        var list = ConvertTheListOfARemovedComposition(provider);
        GarbageCollection.Collect();

        Assert.False(list.IsAlive);
        GC.KeepAlive(provider);
        GC.KeepAlive(converter);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WeakReference ConvertTheListOfARemovedComposition(IServiceProvider provider)
    {
        var compositions = provider.GetRequiredService<PrefabManager>();
        compositions.Edits.AddItem(typeof(Composition));
        var composition = (Composition)compositions.SelectedItem;
        Assert.NotNull(Convert(composition.LayerManager, ListAction.RemoveItem));

        compositions.Edits.RemoveItem(composition);
        provider.GetRequiredService<UndoManager>().Clear();
        return new WeakReference(composition.LayerManager);
    }
}
