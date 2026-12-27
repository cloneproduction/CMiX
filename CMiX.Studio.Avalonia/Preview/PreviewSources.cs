// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Engine;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Studio.Avalonia.Preview;

// The source list of the preview panels: Preview, then one Output entry per output that a visible root item uses, from the lowest.
// A change of the root stack, of its visibility or of an output updates the list on the next run of the UI thread.
public sealed class PreviewSources
{
    private readonly OutputRules outputRules;
    private readonly PrefabManager stack;
    private readonly ObservableCollection<PreviewSource> sources;
    private readonly CollectionTracker<IControl> tracker;
    private bool refreshPosted;

    public PreviewSources(Project project, ControlRepository repository, OutputRules outputRules, VisibilityProcessor visibility)
    {
        this.outputRules = outputRules;
        stack = ((IStack)project).Stack;
        Preview = new PreviewSource(0);
        sources = [Preview];
        Sources = new ReadOnlyObservableCollection<PreviewSource>(sources);
        Refresh();

        tracker = new CollectionTracker<IControl>(repository.Controls, Listen, StopListening, PostRefresh);
        tracker.Start();
        visibility.Changed += PostRefresh;
        repository.ListsChanged += PostRefresh;
        stack.ManagerData.Items.CollectionChanged += OnListChanged;
        stack.Hidden.PropertyChanged += OnValueChanged;
    }

    // The first entry. It is always in the list.
    public PreviewSource Preview { get; }

    public ReadOnlyObservableCollection<PreviewSource> Sources { get; }

    // The source with the text. Null and a text that is not in the list give Preview.
    public PreviewSource SourceOf(string? text) => sources.FirstOrDefault(source => source.Text == text) ?? Preview;

    // Brings the list to the used outputs. A source that stays keeps its place and its instance.
    public void Refresh()
    {
        refreshPosted = false;
        var outputs = outputRules.UsedOutputs(stack);

        for (var index = sources.Count - 1; index > 0; index--)
        {
            if (!outputs.Contains(sources[index].Output))
                sources.RemoveAt(index);
        }

        for (var index = 0; index < outputs.Count; index++)
        {
            if (sources.Count <= index + 1 || sources[index + 1].Output != outputs[index])
                sources.Insert(index + 1, new PreviewSource(outputs[index]));
        }
    }

    private void Listen(IControl control)
    {
        if (control is IComposable composable)
            composable.SelectedOutput.PropertyChanged += OnValueChanged;
    }

    private void StopListening(IControl control)
    {
        if (control is IComposable composable)
            composable.SelectedOutput.PropertyChanged -= OnValueChanged;
    }

    private void OnListChanged(object? sender, NotifyCollectionChangedEventArgs e) => PostRefresh();

    private void OnValueChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GenericValue<int>.Value))
            PostRefresh();
    }

    // One refresh after many changes. It runs after the other handlers of the change, so the visible items are up to date.
    private void PostRefresh()
    {
        if (refreshPosted)
            return;

        refreshPosted = true;
        Dispatcher.UIThread.Post(Refresh);
    }
}
