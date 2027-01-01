// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;

namespace CMiX.Core.Engine;

// The render contexts of one render list that are no output of the wall: the worn composables, the preview item and the final outputs.
// Each one has a number (-1, -2, ...), a name, a composable, and the target of its last step.
internal sealed class RenderContexts
{
    private readonly Dictionary<int, string> names = [];
    private readonly Dictionary<int, ComposableBase> composables = [];
    private readonly HashSet<Guid> startedWorn = [];
    private readonly Dictionary<Guid, int> wornTargets = [];
    private readonly List<int> wornContexts = [];
    private readonly List<int> finalOutputs = [];
    private readonly List<int> finalContexts = [];
    private readonly Dictionary<int, int> finalTargets = [];
    private int count;

    public int PreviewContext { get; private set; }

    public int PreviewTarget { get; private set; } = -1;

    public IReadOnlyList<int> FinalOutputs => finalOutputs;

    // The worn contexts in the order that they end, so a context comes after the contexts that it reads. Then the preview
    // context, which reads the worn contexts. Then the final contexts, which read the worn contexts.
    public IEnumerable<int> InOrder
    {
        get
        {
            var contexts = new List<int>(wornContexts);
            if (PreviewContext < 0)
                contexts.Add(PreviewContext);

            contexts.AddRange(finalContexts);
            return contexts;
        }
    }

    public int FinalTargetOf(int output) => finalTargets.GetValueOrDefault(output, -1);

    public int WornTargetOf(Guid itemId) => wornTargets.GetValueOrDefault(itemId, -1);

    public ComposableBase ComposableOf(int context) => composables.GetValueOrDefault(context);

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

    // A context with no step starts no other context, so its number is the last one and goes back.
    public void EndWorn(ComposableBase worn, int context, int target)
    {
        if (target < 0)
        {
            GiveBack(context);
            return;
        }

        wornContexts.Add(context);
        wornTargets.Add(worn.ID, target);
        composables.Add(context, worn);
    }

    // A preview item with no step gives no context, and its number goes back.
    public void EndPreview(ComposableBase composable, int context, int target)
    {
        if (target < 0)
        {
            GiveBack(context);
            return;
        }

        PreviewContext = context;
        PreviewTarget = target;
        composables.Add(context, composable);
    }

    // An output with no step gives no final context, and its number goes back.
    public void EndFinalOutput(ComposableBase composable, int output, int context, int target)
    {
        if (target < 0)
        {
            GiveBack(context);
            return;
        }

        finalOutputs.Add(output);
        finalContexts.Add(context);
        finalTargets.Add(output, target);
        composables.Add(context, composable);
    }

    public bool SameAs(RenderContexts other) =>
        PreviewContext == other.PreviewContext
        && PreviewTarget == other.PreviewTarget
        && InOrder.SequenceEqual(other.InOrder)
        && wornTargets.Count == other.wornTargets.Count
        && !wornTargets.Except(other.wornTargets).Any()
        && finalOutputs.SequenceEqual(other.finalOutputs)
        && !finalTargets.Except(other.finalTargets).Any();

    // A context with no step gives its number back when it is the last number.
    private void GiveBack(int context)
    {
        if (context == -count)
            count--;
    }
}
