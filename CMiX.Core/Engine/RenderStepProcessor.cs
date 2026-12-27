// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Specialized;
using System.ComponentModel;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Engine;

// Gives the render list: for each output, one flat list of steps in render order, and the pictures on the venue mesh.
// A hidden item, an item muted by solo and a hidden list give no step. An empty group gives no step and no picture.
// A root group, a root scene and a root texture give a picture. A root filter gives hidden groups.
// A composable that a visible entity of a scene wears renders one more time, in a context of its own, before the scene.
// On an engine that draws the preview, the item that the Preview shows renders one more time too, in a context of its own.
// On that engine, each output that a root item uses also renders whole, in a final context of its own.
// The targets are numbered over all the contexts, so each step of the list writes its own target.
// It keeps the list and makes it again on the first read after a change. Call it on the thread that changes the controls.
public class RenderStepProcessor
{
    private readonly Project project;
    private readonly VisibleItemsProcessor items;
    private readonly ControlRepository repository;
    private readonly OutputRules outputRules;
    private readonly TextureListProcessor textures;
    private readonly ControlFactory factory;
    private readonly CollectionTracker<IControl> tracker;
    private RenderList current;
    private bool stale = true;
    private bool drawsPreview;
    private Composition hiddenGroup;

    public RenderStepProcessor(
        Project project,
        VisibleItemsProcessor items,
        ControlRepository repository,
        OutputRules outputRules,
        TextureListProcessor textures,
        VisibilityProcessor visibility,
        ControlFactory factory)
    {
        this.project = project;
        this.items = items;
        this.repository = repository;
        this.outputRules = outputRules;
        this.textures = textures;
        this.factory = factory;
        tracker = new CollectionTracker<IControl>(repository.Controls, Listen, StopListening, MarkStale);
        tracker.Start();
        visibility.Changed += MarkStale;
        repository.ListsChanged += MarkStale;
        project.PreviewItem.PropertyChanged += OnValueChanged;
    }

    // Raised after the list is made again and differs from the list before.
    public event Action Changed;

    // Raised when a change makes the kept list out of date. A next change before a read raises nothing.
    public event Action Stale;

    // The render contexts: first the worn composables (-1, -2, ...), each after the composables that it wears, then the
    // preview context, then the final contexts from the lowest output, then the outputs that show a picture, from the lowest number.
    public IReadOnlyList<int> Outputs => Current.Outputs;

    // True when this engine draws the preview item. The engine patch sets it per machine. It is not synced and not saved.
    public bool DrawsPreview
    {
        get => drawsPreview;
        set
        {
            if (drawsPreview == value)
                return;

            drawsPreview = value;
            MarkStale();
        }
    }

    // The target of a worn composable in its own context, or -1 when no entity wears it.
    public int GetWornTarget(Guid itemId) => Current.WornTargetOf(itemId);

    // The group or the scene that a worn context or the preview context renders, or null for an output and for a number that is
    // no context. A texture and a root filter in the preview context, and a final context, give the hidden group.
    public ComposableBase GetComposable(int output) => Current.ComposableOf(output);

    // The id of the item that the Preview shows, a synced value of the project.
    public Guid PreviewItemId => project.PreviewItem.Value;

    // The context of the preview item: not tiled, in Outputs after the worn contexts. 0 when this engine does not draw the
    // preview, and when the preview item gives no step.
    public int PreviewContext => Current.PreviewContext;

    // The target of the last step of the preview context, or -1 when the preview context is 0.
    public int PreviewTarget => Current.PreviewTarget;

    // The outputs that have a final context, from the lowest. Empty when this engine does not draw the preview.
    public IReadOnlyList<int> FinalOutputs => Current.FinalOutputs;

    // The target of the last step of the final context of the output, or -1 when the output has no final context.
    public int GetFinalOutputTarget(int output) => Current.FinalTargetOf(output);

    // The steps of one context, in render order. A number that is no context gives none.
    public IReadOnlyList<RenderStep> GetSteps(int output) => Current.StepsOf(output);

    // The pictures on the venue mesh, back first.
    public IReadOnlyList<RenderOutputPicture> OutputPictures => Current.Pictures;

    // The count of the targets that the steps of all the outputs write.
    public int TargetCount => Current.TargetCount;

    // The keys of the engine filter objects that the render list needs, one per filter of each Filter step.
    public IReadOnlyList<string> FilterKeys => Current.FilterKeys;

    // The render list as text, with the names of the items. For the debug view of the engine.
    public string StepsText => RenderStepText.Of(this, repository);

    // The composable of a hidden group: visible, Normal, full opacity, no mask. It is in no list of the project.
    public Composition HiddenGroup => hiddenGroup ??= (Composition)factory.Create(typeof(Composition));

    // The visible texture sources that the steps of one output read, at any depth of the groups.
    public IReadOnlyList<Guid> GetTextureSourceIds(int output)
    {
        var itemIds = new HashSet<Guid>();
        foreach (var step in Current.StepsOf(output))
        {
            itemIds.Add(step.ItemId);
            itemIds.UnionWith(step.ItemIds);
        }

        itemIds.Remove(Guid.Empty);
        return textures.GetTextureSourceIds(itemIds);
    }

    // The kept list. A list that is the same as the kept one keeps the kept one.
    private RenderList Current
    {
        get
        {
            if (!stale)
                return current;

            var built = Build();
            stale = false;
            if (current is not null && built.SameAs(current))
                return current;

            current = built;
            Changed?.Invoke();
            return current;
        }
    }

    private void MarkStale()
    {
        if (stale)
            return;

        stale = true;
        Stale?.Invoke();
    }

    // Listens to what Build reads of a control: the stack and its Hidden, the output of a composable, the entities of
    // a scene, and the composables that an entity wears.
    private void Listen(IControl control)
    {
        if (control is IStack stack)
            ListenTo(stack.Stack);

        if (control is IComposable composable)
            composable.SelectedOutput.PropertyChanged += OnValueChanged;

        if (control is Layer scene)
            ListenTo(scene.ModelEntityManager);

        if (control is ITexturable texturable)
            ListenTo(texturable.Texture.DiffuseTexture.TextureManager);
    }

    private void StopListening(IControl control)
    {
        if (control is IStack stack)
            StopListeningTo(stack.Stack);

        if (control is IComposable composable)
            composable.SelectedOutput.PropertyChanged -= OnValueChanged;

        if (control is Layer scene)
            StopListeningTo(scene.ModelEntityManager);

        if (control is ITexturable texturable)
            StopListeningTo(texturable.Texture.DiffuseTexture.TextureManager);
    }

    private void ListenTo(PrefabManager list)
    {
        list.ManagerData.Items.CollectionChanged += OnListChanged;
        list.Hidden.PropertyChanged += OnValueChanged;
    }

    private void StopListeningTo(PrefabManager list)
    {
        list.ManagerData.Items.CollectionChanged -= OnListChanged;
        list.Hidden.PropertyChanged -= OnValueChanged;
    }

    private void OnListChanged(object sender, NotifyCollectionChangedEventArgs e) => MarkStale();

    private void OnValueChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GenericValue<int>.Value))
            MarkStale();
    }

    private RenderList Build()
    {
        var list = new RenderList();
        var stack = ((IStack)project).Stack;
        AddRootStack(BackFirst(stack), stack, list);

        if (DrawsPreview)
        {
            AddPreview(list);
            AddFinalOutputs(stack, list);
        }

        return list;
    }

    // Walks the items of the root stack from the back. Each item renders on its output and gives a picture.
    private void AddRootStack(IEnumerable<IControl> backFirst, PrefabManager stack, RenderList list)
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

            AddRootItem(item, outputRules.OutputOf(item, stack), list);
        }

        if (filterIds.Count > 0)
            AddRootFilters(filterIds, list);
    }

    // Renders each output that a root item uses whole, in a final context of its own, not tiled: the steps of the wall of that
    // output, then the blend of its pictures. So a root filter runs one time per run of items of the output, as on the wall.
    private void AddFinalOutputs(PrefabManager stack, RenderList list)
    {
        foreach (var output in outputRules.UsedOutputs(stack))
        {
            var context = list.NextWornContext("final");
            var target = list.WriteWholeOutput(list, output, context, HiddenGroup.ID);
            list.EndFinalOutput(HiddenGroup, output, context, target);
        }
    }

    // Renders the preview item whole, in a context of its own, as a worn composable. A texture renders in the context of the
    // hidden group.
    private void AddPreview(RenderList list)
    {
        var shown = ShownByPreview(repository.GetControl(project.PreviewItem.Value));
        if (shown is null)
            return;

        if (shown is ITextureFilter)
        {
            AddFilterPreview(shown, list);
            return;
        }

        var context = list.NextWornContext("preview");
        list.EndPreview(shown as ComposableBase ?? HiddenGroup, context, AddStackItem(shown, context, list));
    }

    // A filter of the stack of a group shows the steps of that group up to the place of the filter. A hidden filter gives no step,
    // so it shows the items below its place.
    private void AddFilterPreview(IControl filter, RenderList list)
    {
        var group = GroupOf(filter);
        if (group is null)
        {
            AddRootFilterPreview(filter, list);
            return;
        }

        var context = list.NextWornContext("preview");
        var target = AddStack(group, BackFirstUpTo(((IStack)group).Stack, filter), context, list);
        list.EndPreview(group, context, target);
    }

    // A root filter shows its result on the output of the nearest item below it: the wall of that output, made from the root
    // items up to the filter only, whole, as a final context. With no item on an output below it, it gives no context.
    private void AddRootFilterPreview(IControl filter, RenderList list)
    {
        var stack = ((IStack)project).Stack;
        var below = BackFirstUpTo(stack, filter).ToArray();
        var output = below
            .Where(item => item is not ITextureFilter)
            .Select(item => outputRules.OutputOf(item, stack))
            .LastOrDefault(shownOutput => shownOutput != 0);
        if (output == 0)
            return;

        // The worn contexts of these items are in the list already: the wall holds every item of the cut wall.
        var cutWall = new RenderList();
        AddRootStack(below, stack, cutWall);

        var context = list.NextWornContext("preview");
        list.EndPreview(HiddenGroup, context, list.WriteWholeOutput(cutWall, output, context, HiddenGroup.ID));
    }

    // The item that the Preview renders: a group, a scene, a texture, a filter of the stack of a group, or a root filter. Any
    // other item, as an entity or an own filter of a texture, gives its nearest owner that renders. The project gives none.
    private IControl ShownByPreview(IControl item)
    {
        for (var current = item; current is not null and not Project; current = OwnerOf(current))
        {
            if (current is Composition or Layer or ITextureSource)
                return current;

            if (current is ITextureFilter && IsInAStack(current))
                return current;
        }

        return null;
    }

    // True for a filter row of the stack of a group or of the root stack. False for an own filter.
    private bool IsInAStack(IControl filter)
    {
        foreach (var list in repository.ListsOf(filter))
        {
            if (list.Owner is IStack owner && ReferenceEquals(owner.Stack.Collection, list))
                return true;
        }

        return false;
    }

    private IControl OwnerOf(IControl control) => repository.ListsOf(control).FirstOrDefault()?.Owner;

    // The group whose stack holds the filter, or null for an own filter and for a root filter.
    private Composition GroupOf(IControl filter)
    {
        foreach (var list in repository.ListsOf(filter))
        {
            if (list.Owner is Composition group && ReferenceEquals(((IStack)group).Stack.Collection, list))
                return group;
        }

        return null;
    }

    // The visible items of a stack from the back up to the place of the item. The item is one of them when it is visible.
    private IEnumerable<IControl> BackFirstUpTo(PrefabManager stack, IControl item)
    {
        var all = stack.ManagerData.Items;
        var fromThePlace = all.Skip(all.IndexOf(item)).Select(below => below.ID).ToHashSet();
        return BackFirst(stack).Where(visible => fromThePlace.Contains(visible.ID));
    }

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
        var target = list.WriteHiddenGroup(output, RenderStepKind.Filter, blend, filterIds.ToArray(), [], $"{list.NameOf(output)}/root/{backItemId}");
        list.AddHiddenPicture(new RenderOutputPicture(Guid.Empty, target, output), backItemId);
    }

    // Walks the stack of the group from the back. A filter row splits the stack: the items below it blend to one target,
    // the filters that touch run on that target as one step, and the result is the source of the blend above them.
    // In a stack the bottom filter runs first. The blend and the filter of a split have no item id.
    // Gives the target of the stack, or -1 when the stack gives no step.
    private int AddStack(Composition group, int output, RenderList list) =>
        AddStack(group, BackFirst(((IStack)group).Stack), output, list);

    // The same for the items of the stack of the group, from the back.
    private int AddStack(Composition group, IEnumerable<IControl> backFirst, int output, RenderList list)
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

    // Blends the items of the run to one target and runs the filters on it. With nothing below, the filters give no step.
    // The key starts with the name of the context, so it stays when the number of the context changes.
    private static void AddFilters(StackRun run, int output, RenderList list)
    {
        var below = run.Source;
        if (run.ItemIds.Count > 0)
            below = list.Write(output, RenderStepKind.Blend, Guid.Empty, run.Source, run.ItemIds.ToArray(), run.Targets.ToArray(), string.Empty);

        if (below >= 0)
            run.Source = list.Write(output, RenderStepKind.Filter, Guid.Empty, below, run.FilterIds.ToArray(), [], $"{list.NameOf(output)}/{run.FilterIds[0]}");

        run.ItemIds.Clear();
        run.Targets.Clear();
        run.FilterIds.Clear();
    }

    // Gives the target of one item of a stack, or -1 when the item gives no step.
    // The engine runs the own filters of a scene or a texture inside its Scene or Texture step.
    private int AddStackItem(IControl item, int output, RenderList list)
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
        if (!list.StartWorn(worn.ID))
            return;

        var context = list.NextWornContext($"worn/{worn.ID}");
        var target = AddStackItem(worn, context, list);
        list.EndWorn(worn, context, target);
    }

    // The visible items of a stack, from the bottom of the list to the top. The top of a stack is in front.
    private IEnumerable<IControl> BackFirst(PrefabManager stack) =>
        items.GetVisibleIds(stack).Reverse().Select(repository.GetControl);

    // The items of a stack above the last split, and the filter rows that touch above them.
    private sealed class StackRun
    {
        // The target under the items: the result of the last split, or -1.
        public int Source { get; set; } = -1;

        public List<Guid> ItemIds { get; } = [];

        public List<int> Targets { get; } = [];

        public List<Guid> FilterIds { get; } = [];
    }

    private sealed class RenderList
    {
        private readonly SortedDictionary<int, List<RenderStep>> steps = [];
        private readonly Dictionary<int, Guid> backItemIds = [];
        private readonly List<string> filterKeys = [];
        private readonly HashSet<Guid> startedWorn = [];
        private readonly Dictionary<Guid, int> wornTargets = [];
        private readonly List<int> wornContexts = [];
        private readonly Dictionary<int, ComposableBase> wornComposables = [];
        private readonly List<int> finalOutputs = [];
        private readonly List<int> finalContexts = [];
        private readonly Dictionary<int, int> finalTargets = [];
        private readonly Dictionary<int, string> contextNames = [];
        private int wornContextCount;
        private int[] outputs;

        public List<RenderOutputPicture> Pictures { get; } = [];

        public int PreviewContext { get; private set; }

        public int PreviewTarget { get; private set; } = -1;

        public int TargetCount { get; private set; }

        public IReadOnlyList<string> FilterKeys => filterKeys;

        public IReadOnlyList<int> Outputs => outputs ??= MakeOutputs();

        public IReadOnlyList<int> FinalOutputs => finalOutputs;

        public int FinalTargetOf(int output)
        {
            if (finalTargets.TryGetValue(output, out var target))
                return target;

            return -1;
        }

        public int WornTargetOf(Guid itemId)
        {
            if (wornTargets.TryGetValue(itemId, out var target))
                return target;

            return -1;
        }

        public ComposableBase ComposableOf(int context) => wornComposables.GetValueOrDefault(context);

        // False when the composable is already worn in this list. This also stops a loop of a file that holds one.
        public bool StartWorn(Guid itemId) => startedWorn.Add(itemId);

        // The name says what the context renders: "worn/" and the id of the composable, "preview" or "final".
        public int NextWornContext(string name)
        {
            wornContextCount++;
            contextNames[-wornContextCount] = name;
            return -wornContextCount;
        }

        // The first part of the filter keys of a context: its name, or the number of a wall output.
        public string NameOf(int context)
        {
            if (contextNames.TryGetValue(context, out var name))
                return name;

            return context.ToString();
        }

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
                    key = $"{NameOf(context)}/{key}";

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

        // A context with no step starts no other context, so its number is the last one and goes back.
        public void EndWorn(ComposableBase worn, int context, int target)
        {
            if (target < 0)
            {
                GiveBack(context);
                return;
            }

            outputs = null;
            wornContexts.Add(context);
            wornTargets.Add(worn.ID, target);
            wornComposables.Add(context, worn);
        }

        // A preview item with no step gives no context, and its number goes back.
        public void EndPreview(ComposableBase composable, int context, int target)
        {
            if (target < 0)
            {
                GiveBack(context);
                return;
            }

            outputs = null;
            PreviewContext = context;
            PreviewTarget = target;
            wornComposables.Add(context, composable);
        }

        // An output with no step gives no final context, and its number goes back.
        public void EndFinalOutput(ComposableBase composable, int output, int context, int target)
        {
            if (target < 0)
            {
                GiveBack(context);
                return;
            }

            outputs = null;
            finalOutputs.Add(output);
            finalContexts.Add(context);
            finalTargets.Add(output, target);
            wornComposables.Add(context, composable);
        }

        // A context with no step gives its number back when it is the last number.
        private void GiveBack(int context)
        {
            if (context == -wornContextCount)
                wornContextCount--;
        }

        // The worn contexts in the order that they end, so a context comes after the contexts that it reads. Then the preview
        // context, which reads the worn contexts. Then the final contexts, which read the worn contexts. Then the outputs.
        private int[] MakeOutputs()
        {
            var contexts = new List<int>(wornContexts);
            if (PreviewContext < 0)
                contexts.Add(PreviewContext);

            contexts.AddRange(finalContexts);

            contexts.AddRange(steps.Keys.Where(output => output > 0));
            return contexts.ToArray();
        }

        // True when the two lists hold the same steps and the same pictures.
        public bool SameAs(RenderList other)
        {
            if (TargetCount != other.TargetCount || !Pictures.SequenceEqual(other.Pictures))
                return false;

            if (PreviewContext != other.PreviewContext || PreviewTarget != other.PreviewTarget)
                return false;

            if (!Outputs.SequenceEqual(other.Outputs) || !steps.Keys.SequenceEqual(other.steps.Keys))
                return false;

            if (wornTargets.Count != other.wornTargets.Count || wornTargets.Except(other.wornTargets).Any())
                return false;

            if (!finalOutputs.SequenceEqual(other.finalOutputs) || finalTargets.Except(other.finalTargets).Any())
                return false;

            foreach (var (output, outputSteps) in steps)
            {
                var otherSteps = other.steps[output];
                if (outputSteps.Count != otherSteps.Count)
                    return false;

                for (var i = 0; i < outputSteps.Count; i++)
                {
                    if (!SameStep(outputSteps[i], otherSteps[i]))
                        return false;
                }
            }

            return true;
        }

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

        // The step writes the next target.
        private int Add(int output, RenderStep step)
        {
            if (!steps.TryGetValue(output, out var outputSteps))
            {
                outputSteps = [];
                steps.Add(output, outputSteps);
            }

            outputs = null;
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
}
