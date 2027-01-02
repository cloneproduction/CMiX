// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Core.Rendering.RenderSteps;

namespace CMiX.Studio.Avalonia.Preview;

// The sources of the preview panels: Preview, and one Output source per slot of the output mapping. An output is used while a
// visible root item uses it. A change of the root stack, of its visibility or of an output updates the used outputs on the next
// run of the UI thread.
public sealed class PreviewSources
{
    private readonly OutputRules outputRules;
    private readonly PrefabManager stack;
    private bool refreshPosted;

    public PreviewSources(Project project, OutputRules outputRules, RenderStepWatcher watcher)
    {
        this.outputRules = outputRules;
        stack = ((IStack)project).Stack;
        Preview = new PreviewSource(0, null);
        Outputs = project.OutputMappingManager.Items.Select((slot, index) => new PreviewSource(index + 1, slot)).ToArray();
        Refresh();

        watcher.Changed += PostRefresh;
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

    // One refresh after many changes. It runs after the other handlers of the change, so the visible items are up to date.
    private void PostRefresh()
    {
        if (refreshPosted)
            return;

        refreshPosted = true;
        Dispatcher.UIThread.Post(Refresh);
    }
}
