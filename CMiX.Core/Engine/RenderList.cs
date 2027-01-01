// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Engine;

// One render list: the steps of each context and of each output of the wall, the targets that they write, and the pictures on
// the venue mesh. RenderStepProcessor fills it. It does not change after that.
internal sealed class RenderList
{
    private readonly SortedDictionary<int, List<RenderStep>> steps = [];
    private readonly Dictionary<int, Guid> backItemIds = [];
    private readonly List<string> filterKeys = [];
    private int[] outputs;

    public RenderContexts Contexts { get; } = new();

    public List<RenderOutputPicture> Pictures { get; } = [];

    public int TargetCount { get; private set; }

    public IReadOnlyList<string> FilterKeys => filterKeys;

    // The contexts, then the outputs of the wall from the lowest. Read it only when the list is filled.
    public IReadOnlyList<int> Outputs => outputs ??= [.. Contexts.InOrder, .. steps.Keys.Where(output => output > 0)];

    public IReadOnlyList<RenderStep> StepsOf(int output)
    {
        if (steps.TryGetValue(output, out var outputSteps))
            return outputSteps;

        return [];
    }

    // The item at the back of a picture: the item of the picture, or for a hidden group the back item of its run.
    public Guid BackItemOf(RenderOutputPicture picture)
    {
        if (picture.ItemId != Guid.Empty)
            return picture.ItemId;

        return backItemIds[picture.Target];
    }

    public void AddHiddenPicture(RenderOutputPicture picture, Guid backItemId)
    {
        Pictures.Add(picture);
        backItemIds.Add(picture.Target, backItemId);
    }

    // Adds a step to the steps of the output and gives the new target that it writes.
    public int Write(int output, RenderStepKind kind, Guid itemId, int source, IReadOnlyList<Guid> itemIds, IReadOnlyList<int> targets, string key) =>
        Add(output, new RenderStep(kind, itemId, TargetCount, source, itemIds, targets, key, false));

    // Adds a step of the hidden group of a root filter. It has no item id. Gives the new target that it writes.
    public int WriteHiddenGroup(int output, RenderStepKind kind, int source, IReadOnlyList<Guid> itemIds, IReadOnlyList<int> targets, string key) =>
        Add(output, new RenderStep(kind, Guid.Empty, TargetCount, source, itemIds, targets, key, true));

    // Copies the steps of one output of the wall to the context, each with a new target, then blends the pictures of that
    // output. One picture of a hidden group is the result with no blend. The key of a copy starts with the name of the context.
    // Gives the target of the result, or -1 when the output has no picture.
    public int WriteWholeOutput(RenderList wall, int output, int context, Guid groupId)
    {
        var copies = new Dictionary<int, int> { [-1] = -1 };
        foreach (var step in wall.StepsOf(output).ToArray())
        {
            var key = step.Key;
            if (key.Length > 0)
                key = $"{Contexts.NameOf(context)}/{key}";

            var copy = step with
            {
                Target = TargetCount,
                Source = copies[step.Source],
                Targets = step.Targets.Select(target => copies[target]).ToArray(),
                Key = key,
            };
            copies.Add(step.Target, Add(context, copy));
        }

        var pictures = wall.Pictures.Where(picture => picture.Output == output).ToArray();
        if (pictures.Length == 0)
            return -1;

        if (pictures.Length == 1 && pictures[0].ItemId == Guid.Empty)
            return copies[pictures[0].Target];

        var itemIds = pictures.Select(picture => picture.ItemId).ToArray();
        var targets = pictures.Select(picture => copies[picture.Target]).ToArray();
        return Write(context, RenderStepKind.Blend, groupId, -1, itemIds, targets, string.Empty);
    }

    // True when the two lists hold the same contexts, the same steps and the same pictures.
    public bool SameAs(RenderList other)
    {
        if (TargetCount != other.TargetCount || !Pictures.SequenceEqual(other.Pictures) || !Contexts.SameAs(other.Contexts))
            return false;

        if (!steps.Keys.SequenceEqual(other.steps.Keys))
            return false;

        return steps.All(pair => SameSteps(pair.Value, other.steps[pair.Key]));
    }

    private static bool SameSteps(List<RenderStep> steps, List<RenderStep> others) =>
        steps.Count == others.Count && steps.Zip(others).All(pair => SameStep(pair.First, pair.Second));

    // The record compares its lists by reference, so the lists are compared item by item.
    private static bool SameStep(RenderStep step, RenderStep other) =>
        step.Kind == other.Kind
        && step.ItemId == other.ItemId
        && step.Target == other.Target
        && step.Source == other.Source
        && step.ItemIds.SequenceEqual(other.ItemIds)
        && step.Targets.SequenceEqual(other.Targets)
        && step.Key == other.Key
        && step.IsHiddenGroup == other.IsHiddenGroup;

    // The step writes the next target.
    private int Add(int output, RenderStep step)
    {
        if (!steps.TryGetValue(output, out var outputSteps))
        {
            outputSteps = [];
            steps.Add(output, outputSteps);
        }

        TargetCount++;
        outputSteps.Add(step);
        if (step.Kind == RenderStepKind.Filter)
        {
            foreach (var filterId in step.ItemIds)
                filterKeys.Add(step.FilterKeyOf(filterId));
        }

        return step.Target;
    }
}
