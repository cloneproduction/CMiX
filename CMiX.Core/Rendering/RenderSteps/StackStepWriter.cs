// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Prefabs.Visibility;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;

namespace CMiX.Core.Rendering.RenderSteps;

// Writes the steps of the stacks to a render list: the root stack, the groups, and the composables that the entities wear.
// A hidden item, an item muted by solo and a hidden list give no step. An empty group gives no step and no picture.
// A root group, a root scene and a root texture give a picture. A root filter gives hidden groups.
// A composable that a visible entity of a scene wears renders one more time, in a context of its own, before the scene.
public class StackStepWriter
{
    private readonly Project project;
    private readonly VisibleItemsProcessor items;
    private readonly ControlRepository repository;
    private readonly OutputRules outputRules;

    public StackStepWriter(Project project, VisibleItemsProcessor items, ControlRepository repository, OutputRules outputRules)
    {
        this.project = project;
        this.items = items;
        this.repository = repository;
        this.outputRules = outputRules;
    }

    private PrefabManager RootStack => ((IStack)project).Stack;

    internal void AddRootStack(RenderList list) => AddRootStack(BackFirst(RootStack), list);

    // Walks the items of the root stack from the back. Each item renders on its output and gives a picture.
    internal void AddRootStack(IEnumerable<IControl> backFirst, RenderList list)
    {
        var filterIds = new List<Guid>();

        foreach (var item in backFirst)
        {
            if (item is ITextureFilter)
            {
                filterIds.Add(item.ID);
                continue;
            }

            if (filterIds.Count > 0)
                AddRootFilters(filterIds, list);

            AddRootItem(item, outputRules.OutputOf(item, RootStack), list);
        }

        if (filterIds.Count > 0)
            AddRootFilters(filterIds, list);
    }

    // Walks the stack of the group from the back. A filter row splits the stack: the items below it blend to one target,
    // the filters that touch run on that target as one step, and the result is the source of the blend above them.
    // In a stack the bottom filter runs first. The blend and the filter of a split have no item id.
    // Gives the target of the stack, or -1 when the stack gives no step.
    internal int AddStack(Composition group, int output, RenderList list) =>
        AddStack(group, BackFirst(((IStack)group).Stack), output, list);

    // The same for the items of the stack of the group, from the back.
    internal int AddStack(Composition group, IEnumerable<IControl> backFirst, int output, RenderList list)
    {
        var run = new StackRun();
        foreach (var item in backFirst)
        {
            if (item is ITextureFilter)
            {
                run.FilterIds.Add(item.ID);
                continue;
            }

            if (run.FilterIds.Count > 0)
                AddFilters(run, output, list);

            var target = AddStackItem(item, output, list);
            if (target >= 0)
            {
                run.ItemIds.Add(item.ID);
                run.Targets.Add(target);
            }
        }

        if (run.FilterIds.Count > 0)
            AddFilters(run, output, list);

        if (run.ItemIds.Count == 0)
            return run.Source;

        return list.Write(output, RenderStepKind.Blend, group.ID, run.Source, run.ItemIds, run.Targets, string.Empty);
    }

    // Gives the target of one item of a stack, or -1 when the item gives no step.
    // The engine runs the own filters of a scene or a texture inside its Scene or Texture step.
    internal int AddStackItem(IControl item, int output, RenderList list)
    {
        if (item is Composition group)
            return AddStack(group, output, list);

        if (item is Layer scene)
        {
            AddWornBy(scene, list);
            return list.Write(output, RenderStepKind.Scene, scene.ID, -1, [], [], string.Empty);
        }

        if (item is ITextureSource)
            return list.Write(output, RenderStepKind.Texture, item.ID, -1, [], [], string.Empty);

        return -1;
    }

    // The visible items of a stack, from the bottom of the list to the top. The top of a stack is in front.
    internal IEnumerable<IControl> BackFirst(PrefabManager stack) =>
        items.GetVisibleIds(stack).Reverse().Select(repository.GetControl);

    // A root item on output 0 shows on no output: it gives no step and no picture.
    private void AddRootItem(IControl item, int output, RenderList list)
    {
        if (output == 0)
            return;

        var target = AddStackItem(item, output, list);
        if (target >= 0)
            list.Pictures.Add(new RenderOutputPicture(item.ID, target, output));
    }

    // A root filter acts on each output separately. It replaces the pictures below it with one hidden group per run of
    // consecutive pictures of one output. Root filters that touch act as one. With nothing below, they give no step.
    private static void AddRootFilters(List<Guid> filterIds, RenderList list)
    {
        var below = list.Pictures.ToArray();
        list.Pictures.Clear();

        var start = 0;
        while (start < below.Length)
        {
            var end = start + 1;
            while (end < below.Length && below[end].Output == below[start].Output)
                end++;

            AddHiddenGroup(below[start..end], filterIds, list);
            start = end;
        }

        filterIds.Clear();
    }

    // A hidden group is a Blend step and a Filter step with no item id. Its picture has no item id, normal blend and
    // full opacity. Each hidden group lists the filters again: the engine keys its filter copy by the step key and the filter id.
    // The key names the back item of the run, so it follows that item when the root items move.
    private static void AddHiddenGroup(RenderOutputPicture[] run, List<Guid> filterIds, RenderList list)
    {
        var output = run[0].Output;
        var backItemId = list.BackItemOf(run[0]);
        var itemIds = run.Select(picture => picture.ItemId).ToArray();
        var targets = run.Select(picture => picture.Target).ToArray();

        var blend = list.WriteHiddenGroup(output, RenderStepKind.Blend, -1, itemIds, targets, string.Empty);
        var target = list.WriteHiddenGroup(output, RenderStepKind.Filter, blend, filterIds.ToArray(), [], $"{list.Contexts.NameOf(output)}/root/{backItemId}");
        list.AddHiddenPicture(new RenderOutputPicture(Guid.Empty, target, output), backItemId);
    }

    // Blends the items of the run to one target and runs the filters on it. With nothing below, the filters give no step.
    // The key starts with the name of the context, so it stays when the number of the context changes.
    private static void AddFilters(StackRun run, int output, RenderList list)
    {
        var below = run.Source;
        if (run.ItemIds.Count > 0)
            below = list.Write(output, RenderStepKind.Blend, Guid.Empty, run.Source, run.ItemIds.ToArray(), run.Targets.ToArray(), string.Empty);

        if (below >= 0)
            run.Source = list.Write(output, RenderStepKind.Filter, Guid.Empty, below, run.FilterIds.ToArray(), [], $"{list.Contexts.NameOf(output)}/{run.FilterIds[0]}");

        run.ItemIds.Clear();
        run.Targets.Clear();
        run.FilterIds.Clear();
    }

    // Renders each group and each scene that a visible entity of the scene wears, in a context of its own.
    // A texture source that an entity wears renders as an entity texture, with no context.
    private void AddWornBy(Layer scene, RenderList list)
    {
        foreach (var entity in items.GetVisibleIds(scene.ModelEntityManager).Select(repository.GetControl).OfType<ITexturable>())
        {
            var textures = entity.Texture.DiffuseTexture.TextureManager;
            foreach (var worn in items.GetVisibleIds(textures).Select(repository.GetControl).OfType<ComposableBase>())
                AddWorn(worn, list);
        }
    }

    // A composable renders one time per list, however many entities wear it. A composable with no step gives no context.
    private void AddWorn(ComposableBase worn, RenderList list)
    {
        if (!list.Contexts.StartWorn(worn.ID))
            return;

        var context = list.Contexts.Start($"worn/{worn.ID}");
        var target = AddStackItem(worn, context, list);
        list.Contexts.End(new RenderContext(context, RenderContextKind.Worn, worn, worn.TextureResolution.Resolution, 0, target));
    }

    // The items of a stack above the last split, and the filter rows that touch above them.
    private sealed class StackRun
    {
        // The target under the items: the result of the last split, or -1.
        public int Source { get; set; } = -1;

        public List<Guid> ItemIds { get; } = [];

        public List<int> Targets { get; } = [];

        public List<Guid> FilterIds { get; } = [];
    }
}
