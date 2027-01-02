// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Rendering.RenderSteps;

// The render contexts of one render list that are no output of the wall: the worn composables, the preview item and the final outputs.
internal sealed class RenderContexts
{
    private readonly Dictionary<int, string> names = [];
    private readonly HashSet<Guid> startedWorn = [];
    private readonly List<RenderContext> ended = [];
    private readonly List<int> finalOutputs = [];
    private int count;

    public int PreviewContext => Preview?.Number ?? 0;

    public int PreviewTarget => Preview?.Target ?? -1;

    public IReadOnlyList<int> FinalOutputs => finalOutputs;

    // The contexts in the order that they end, so a context comes after the contexts that it reads: the worn contexts, then the
    // preview context, then the final contexts.
    public IEnumerable<int> InOrder => ended.Select(context => context.Number);

    public int FinalTargetOf(int output)
    {
        foreach (var context in ended)
            if (context.Kind == RenderContextKind.Final && context.Output == output)
                return context.Target;

        return -1;
    }

    public int WornTargetOf(Guid itemId)
    {
        foreach (var context in ended)
            if (context.Kind == RenderContextKind.Worn && context.Composable.ID == itemId)
                return context.Target;

        return -1;
    }

    public ComposableBase ComposableOf(int number)
    {
        foreach (var context in ended)
            if (context.Number == number)
                return context.Composable;

        return null;
    }

    public Integer2 ResolutionOf(int number)
    {
        foreach (var context in ended)
            if (context.Number == number)
                return context.Resolution;

        return null;
    }

    // The first part of the filter keys of a context: its name, or the number of a wall output.
    public string NameOf(int context) => names.GetValueOrDefault(context) ?? context.ToString();

    // False when the composable is already worn in this list. This also stops a loop of a file that holds one.
    public bool StartWorn(Guid itemId) => startedWorn.Add(itemId);

    // Gives the number of a new context. The name says what it renders: "worn/" and the id of the composable, "preview" or "final".
    public int Start(string name)
    {
        count++;
        names[-count] = name;
        return -count;
    }

    // A context with no step is no context of the list. Its number goes back when it is the last number.
    public void End(RenderContext context)
    {
        if (context.Target < 0)
        {
            if (context.Number == -count)
                count--;

            return;
        }

        ended.Add(context);
        if (context.Kind == RenderContextKind.Final)
            finalOutputs.Add(context.Output);
    }

    public bool SameAs(RenderContexts other) => ended.SequenceEqual(other.ended);

    private RenderContext Preview
    {
        get
        {
            foreach (var context in ended)
                if (context.Kind == RenderContextKind.Preview)
                    return context;

            return null;
        }
    }
}
