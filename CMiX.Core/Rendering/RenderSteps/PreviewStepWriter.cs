// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Rendering.RenderSteps;

// Writes the contexts of an engine that draws the preview: the item that the Preview shows, and each output that a root item
// uses. Each one renders whole, not tiled, in a context of its own.
public class PreviewStepWriter
{
    private readonly Project project;
    private readonly StackStepWriter stacks;
    private readonly OutputRules outputRules;
    private readonly ControlRepository repository;
    private readonly ControlFactory factory;
    private Composition hiddenGroup;

    public PreviewStepWriter(
        Project project,
        StackStepWriter stacks,
        OutputRules outputRules,
        ControlRepository repository,
        ControlFactory factory)
    {
        this.project = project;
        this.stacks = stacks;
        this.outputRules = outputRules;
        this.repository = repository;
        this.factory = factory;
    }

    private PrefabManager RootStack => ((IStack)project).Stack;

    // The composable of a hidden group: visible, Normal, full opacity, no mask. It is in no list of the project.
    internal Composition HiddenGroup => hiddenGroup ??= (Composition)factory.Create(typeof(Composition));

    // Renders each output that a root item uses whole, in a final context of its own, not tiled: the steps of the wall of that
    // output, then the blend of its pictures. So a root filter runs one time per run of items of the output, as on the wall.
    internal void AddFinalOutputs(RenderList list)
    {
        foreach (var output in outputRules.UsedOutputs(RootStack))
        {
            var context = list.Contexts.Start("final");
            var target = WriteWholeOutput(list, output, context, list);
            list.Contexts.End(new RenderContext(context, RenderContextKind.Final, HiddenGroup, ResolutionOfOutput(output), output, target));
        }
    }

    // Renders the preview item whole, in a context of its own, as a worn composable. A texture renders in the context of the
    // hidden group.
    internal void AddPreview(RenderList list)
    {
        var shown = ShownByPreview(repository.GetControl(project.PreviewItem.Value));
        if (shown is null)
            return;

        if (shown is ITextureFilter)
        {
            AddFilterPreview(shown, list);
            return;
        }

        var context = list.Contexts.Start("preview");
        var target = stacks.AddStackItem(shown, context, list);
        var composable = shown as ComposableBase ?? HiddenGroup;
        list.Contexts.End(new RenderContext(context, RenderContextKind.Preview, composable, ResolutionOf(shown), 0, target));
    }

    // A filter of the stack of a group shows the steps of that group up to the place of the filter. A hidden filter gives no step,
    // so it shows the items below its place.
    private void AddFilterPreview(IControl filter, RenderList list)
    {
        var group = StackOwnersOf(filter).OfType<Composition>().FirstOrDefault();
        if (group is null)
        {
            AddRootFilterPreview(filter, list);
            return;
        }

        var context = list.Contexts.Start("preview");
        var target = stacks.AddStack(group, BackFirstUpTo(((IStack)group).Stack, filter), context, list);
        list.Contexts.End(new RenderContext(context, RenderContextKind.Preview, group, ResolutionOf(group), 0, target));
    }

    // A root filter shows its result on the output of the nearest item below it: the wall of that output, made from the root
    // items up to the filter only, whole, as a final context. With no item on an output below it, it gives no context.
    private void AddRootFilterPreview(IControl filter, RenderList list)
    {
        var below = BackFirstUpTo(RootStack, filter).ToArray();
        var output = below
            .Where(item => item is not ITextureFilter)
            .Select(item => outputRules.OutputOf(item, RootStack))
            .LastOrDefault(shownOutput => shownOutput != 0);
        if (output == 0)
            return;

        // The worn contexts of these items are in the list already: the wall holds every item of the cut wall.
        var cutWall = new RenderList();
        stacks.AddRootStack(below, cutWall);

        var context = list.Contexts.Start("preview");
        var target = WriteWholeOutput(cutWall, output, context, list);
        list.Contexts.End(new RenderContext(context, RenderContextKind.Preview, HiddenGroup, ResolutionOfOutput(output), 0, target));
    }

    // A file can hold the number of an output that does not exist: it gives the resolution of the hidden group.
    private Integer2 ResolutionOfOutput(int output)
    {
        var mapping = project.OutputMappingManager.Items.ElementAtOrDefault(output - 1);
        return mapping?.Resolution ?? HiddenGroup.TextureResolution.Resolution;
    }

    // The resolution of the output that the item shows on, through the groups and the scene above it. An item under a composable
    // that is only worn takes the resolution of that composable. An item that shows nowhere takes the one of the hidden group.
    private Integer2 ResolutionOf(IControl item)
    {
        var visited = new HashSet<Guid>();
        var current = item;
        while (current is not null && visited.Add(current.ID))
        {
            var output = outputRules.OutputOf(current, RootStack);
            if (output != 0 && StackOwnersOf(current).OfType<Project>().Any())
                return ResolutionOfOutput(output);

            var group = StackOwnersOf(current).OfType<Composition>().FirstOrDefault();
            if (group is null && current is ComposableBase worn)
                return worn.TextureResolution.Resolution;

            current = group ?? OwnerOf(current);
        }

        return HiddenGroup.TextureResolution.Resolution;
    }

    // The item that the Preview renders: a group, a scene, a texture, a filter of the stack of a group, or a root filter. Any
    // other item, as an entity or an own filter of a texture, gives its nearest owner that renders. The project gives none.
    private IControl ShownByPreview(IControl item)
    {
        for (var current = item; current is not null and not Project; current = OwnerOf(current))
        {
            if (current is Composition or Layer or ITextureSource)
                return current;

            if (current is ITextureFilter && StackOwnersOf(current).Any())
                return current;
        }

        return null;
    }

    // The project or the groups whose stack holds the item. Empty for an own filter and for an item that is only worn.
    private IEnumerable<IStack> StackOwnersOf(IControl item) =>
        repository.ListsOf(item)
            .Where(list => list.Owner is IStack owner && ReferenceEquals(owner.Stack.Collection, list))
            .Select(list => (IStack)list.Owner);

    private IControl OwnerOf(IControl control) => repository.ListsOf(control).FirstOrDefault()?.Owner;

    // The visible items of a stack from the back up to the place of the item. The item is one of them when it is visible.
    private IEnumerable<IControl> BackFirstUpTo(PrefabManager stack, IControl item)
    {
        var all = stack.ManagerData.Items;
        var fromThePlace = all.Skip(all.IndexOf(item)).Select(below => below.ID).ToHashSet();
        return stacks.BackFirst(stack).Where(visible => fromThePlace.Contains(visible.ID));
    }

    // Copies the steps of one output of the wall to the context, then blends the pictures of that output. One picture of a hidden
    // group is the result with no blend. Gives the target of the result, or -1 when the output has no picture.
    private int WriteWholeOutput(RenderList wall, int output, int context, RenderList list)
    {
        var copies = new Dictionary<int, int> { [-1] = -1 };
        foreach (var step in wall.StepsOf(output).ToArray())
            copies.Add(step.Target, list.WriteCopy(context, step, copies));

        var pictures = wall.Pictures.Where(picture => picture.Output == output).ToArray();
        if (pictures.Length == 0)
            return -1;

        if (pictures.Length == 1 && pictures[0].ItemId == Guid.Empty)
            return copies[pictures[0].Target];

        var itemIds = pictures.Select(picture => picture.ItemId).ToArray();
        var targets = pictures.Select(picture => copies[picture.Target]).ToArray();
        return list.Write(context, RenderStepKind.Blend, HiddenGroup.ID, -1, itemIds, targets, string.Empty);
    }
}
