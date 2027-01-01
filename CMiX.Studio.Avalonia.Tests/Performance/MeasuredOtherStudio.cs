// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// A second Studio on the same store, with a project and a peer and no window. Each edit is one undo step and one message.
// It runs on the UI thread of the test, but only when the test calls it, so its work is not in the time of a frame.
// The items that it gets are the items of the first Studio: it finds its own ones by their ID.
internal sealed class MeasuredOtherStudio : IDisposable
{
    private readonly IServiceProvider provider;
    private readonly MeasuredSync sync;
    private readonly ControlRepository repository;
    private readonly TransactionManager transactions;

    // The removals that this Studio did not take back yet.
    private int removals;

    private MeasuredOtherStudio(IServiceProvider provider, MeasuredSync sync)
    {
        this.provider = provider;
        this.sync = sync;
        repository = provider.GetRequiredService<ControlRepository>();
        transactions = provider.GetRequiredService<TransactionManager>();
        // The tree and the item of the Preview follow the selection, as in a Studio with a window.
        provider.GetRequiredService<PreviewSelection>();
    }

    public Project Project => provider.GetRequiredService<Project>();

    public UndoManager UndoManager => provider.GetRequiredService<UndoManager>();

    public string Error => sync.Error;

    public bool IsJoined => sync.IsJoined;

    public bool HasRemovals => removals > 0;

    public static MeasuredOtherStudio Join(InMemorySyncStore store)
    {
        var provider = TestServiceProviderFactory.Create(services => MeasuredSync.UseStore(services, store));
        return new MeasuredOtherStudio(provider, MeasuredSync.StartOnQueueAndPull(provider, store));
    }

    // Applies the messages of the first Studio and sends its own ones.
    public void CatchUp() => sync.CatchUp(wait => wait());

    public void Pull()
    {
        sync.Pull();
        removals = 0;
    }

    public IControl AddLayer(Composition composition, int index)
    {
        IControl added = null!;
        Own(composition).LayerManager.Edits.AddItemAt(typeof(Layer), index, item => added = item);
        return added;
    }

    public IControl AddFilter(IControl layer)
    {
        IControl added = null!;
        Own(layer).TextureModifierManager.Edits.AddItem(typeof(Blur), item => added = item);
        return added;
    }

    // The same value in the project of this Studio.
    public GenericValue<float> ValueOf(GenericValue<float> value) =>
        (GenericValue<float>)provider.GetRequiredService<ControlRegistry>().Find(value.ID);

    // An item of this Studio leaves its list, and no undo brings it back.
    public void Remove(IControl item) => Project.CompositionManager.Edits.RemoveEverywhere(repository.GetControl(item.ID));

    // UndoRemoval brings the item back.
    public void RemoveForNow(IControl item)
    {
        Remove(item);
        removals++;
    }

    public void UndoRemoval()
    {
        transactions.Undo();
        removals--;
    }

    public void Dispose() => sync.Dispose();

    private T Own<T>(T item) where T : class, IControl => (T)repository.GetControl(item.ID);

    private Layer Own(IControl layer) => (Layer)repository.GetControl(layer.ID);
}
