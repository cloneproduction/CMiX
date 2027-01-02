// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Prefabs.Visibility;
using CMiX.Core.Rendering;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Studio.Avalonia.Preview;

// The sources of the preview panels: Preview, and one Output source per slot of the output mapping. An output is used while a
// visible root item uses it. A change of the root stack, of its visibility or of an output updates the used outputs on the next
// run of the UI thread.
public sealed class PreviewSources
{
    private readonly OutputRules outputRules;
    private readonly PrefabManager stack;
    private readonly CollectionTracker<IControl> tracker;
    private bool refreshPosted;

    public PreviewSources(Project project, ControlRepository repository, OutputRules outputRules, VisibilityProcessor visibility)
    {
        this.outputRules = outputRules;
        stack = ((IStack)project).Stack;
        Preview = new PreviewSource(0, null);
        Outputs = project.OutputMappingManager.Items.Select((slot, index) => new PreviewSource(index + 1, slot)).ToArray();
        Refresh();

        tracker = new CollectionTracker<IControl>(repository.Controls, Listen, StopListening, PostRefresh);
        tracker.Start();
        visibility.Changed += PostRefresh;
        repository.ListsChanged += PostRefresh;
        stack.ManagerData.Items.CollectionChanged += OnListChanged;
        stack.Hidden.PropertyChanged += OnValueChanged;
    }

    public PreviewSource Preview { get; }

    // One source per slot of the output mapping, from Output 1. The list never changes.
    public IReadOnlyList<PreviewSource> Outputs { get; }

    // Raised after a refresh that changes the used outputs.
    public event Action? Changed;

    // The used output with the text. Null, an unused output and an other text give Preview.
    public PreviewSource SourceOf(string? text) => Outputs.FirstOrDefault(source => source.IsUsed && source.Text == text) ?? Preview;

    // Sets IsUsed of each output from the used outputs.
    public void Refresh()
    {
        refreshPosted = false;
        var used = outputRules.UsedOutputs(stack);
        var changed = false;

        foreach (var source in Outputs)
        {
            var isUsed = used.Contains(source.Output);
            if (source.IsUsed == isUsed)
                continue;

            source.IsUsed = isUsed;
            changed = true;
        }

        if (changed)
            Changed?.Invoke();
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
