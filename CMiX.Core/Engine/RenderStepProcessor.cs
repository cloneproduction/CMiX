// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Foundation;

namespace CMiX.Core.Engine;

// Gives the render list: for each output, one flat list of steps in render order, and the pictures on the venue mesh.
// A hidden item, an item muted by solo and a hidden list give no step. An empty group gives no step and no picture.
// The targets are numbered over all the outputs, so each step of the list writes its own target.
public class RenderStepProcessor
{
    private readonly Project project;
    private readonly VisibleItemsProcessor items;
    private readonly ControlRepository repository;
    private readonly OutputRules outputRules;

    public RenderStepProcessor(Project project, VisibleItemsProcessor items, ControlRepository repository, OutputRules outputRules)
    {
        this.project = project;
        this.items = items;
        this.repository = repository;
        this.outputRules = outputRules;
    }

    // The outputs that show a picture, from the lowest number.
    public IReadOnlyList<int> Outputs => Build().Outputs;

    // The steps of one output, in render order. An output with no picture gives none.
    public IReadOnlyList<RenderStep> GetSteps(int output) => Build().StepsOf(output);

    // The pictures on the venue mesh, back first.
    public IReadOnlyList<RenderOutputPicture> OutputPictures => Build().Pictures;

    // The count of the targets that the steps of all the outputs write.
    public int TargetCount => Build().TargetCount;

    private RenderList Build()
    {
        var list = new RenderList();
        var stack = ((IStack)project).Stack;

        foreach (var item in BackFirst(stack))
        {
            if (item is Composition group)
                AddRootGroup(group, outputRules.OutputOf(group, stack), list);
        }

        return list;
    }

    private void AddRootGroup(Composition group, int output, RenderList list)
    {
        var target = AddGroup(group, output, list);
        if (target >= 0)
            list.Pictures.Add(new RenderOutputPicture(group.ID, target, output));
    }

    // Gives the target of the group, or -1 when the group gives no step.
    private int AddGroup(Composition group, int output, RenderList list)
    {
        var itemIds = new List<Guid>();
        var targets = new List<int>();
        foreach (var item in BackFirst(group.LayerManager))
        {
            if (item is Layer scene)
            {
                itemIds.Add(scene.ID);
                targets.Add(list.Write(output, RenderStepKind.Scene, scene.ID, -1, [], []));
            }
        }

        if (itemIds.Count == 0)
            return -1;

        var target = list.Write(output, RenderStepKind.Blend, group.ID, -1, itemIds, targets);

        // Today the top filter of the list runs first, so the filters keep the order of the list.
        var filterIds = items.GetVisibleIds(group.TextureModifierManager);
        if (filterIds.Count == 0)
            return target;

        return list.Write(output, RenderStepKind.Filter, group.ID, target, filterIds, []);
    }

    // The visible items of a stack, from the bottom of the list to the top. The top of a stack is in front.
    private IEnumerable<IControl> BackFirst(PrefabManager stack) =>
        items.GetVisibleIds(stack).Reverse().Select(repository.GetControl);

    private sealed class RenderList
    {
        private readonly SortedDictionary<int, List<RenderStep>> steps = [];

        public List<RenderOutputPicture> Pictures { get; } = [];

        public int TargetCount { get; private set; }

        public IReadOnlyList<int> Outputs => steps.Keys.ToArray();

        public IReadOnlyList<RenderStep> StepsOf(int output)
        {
            if (steps.TryGetValue(output, out var outputSteps))
                return outputSteps;

            return [];
        }

        // Adds a step to the steps of the output and gives the new target that it writes.
        public int Write(int output, RenderStepKind kind, Guid itemId, int source, IReadOnlyList<Guid> itemIds, IReadOnlyList<int> targets)
        {
            if (!steps.TryGetValue(output, out var outputSteps))
            {
                outputSteps = [];
                steps.Add(output, outputSteps);
            }

            var target = TargetCount++;
            outputSteps.Add(new RenderStep(kind, itemId, target, source, itemIds, targets));
            return target;
        }
    }
}
