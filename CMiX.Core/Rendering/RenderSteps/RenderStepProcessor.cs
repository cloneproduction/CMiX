// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Rendering.RenderSteps;

// Gives the render list: for each output, one flat list of steps in render order, and the pictures on the venue mesh.
// The targets are numbered over all the contexts, so each step of the list writes its own target.
// It keeps the list and makes it again on the first read after a change. Call it on the thread that changes the controls.
public class RenderStepProcessor
{
    private readonly StackStepWriter stacks;
    private readonly PreviewStepWriter preview;
    private readonly TextureListProcessor textures;
    private readonly ControlRepository repository;
    private RenderList current;
    private bool stale = true;
    private bool drawsPreview;

    public RenderStepProcessor(
        StackStepWriter stacks,
        PreviewStepWriter preview,
        RenderStepWatcher watcher,
        TextureListProcessor textures,
        ControlRepository repository)
    {
        this.stacks = stacks;
        this.preview = preview;
        this.textures = textures;
        this.repository = repository;
        watcher.Changed += MarkStale;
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
    public int GetWornTarget(Guid itemId) => Current.Contexts.WornTargetOf(itemId);

    // The group or the scene that a worn context or the preview context renders, or null for an output and for a number that is
    // no context. A texture and a root filter in the preview context, and a final context, give the hidden group.
    public ComposableBase GetComposable(int output) => Current.Contexts.ComposableOf(output);

    // The resolution of a worn context, of the preview context or of a final context, or null for an output and for a number that
    // is no context. It is live: a change of its value does not make the list again.
    public Integer2 GetResolution(int output) => Current.Contexts.ResolutionOf(output);

    // The context of the preview item: not tiled, in Outputs after the worn contexts. 0 when this engine does not draw the
    // preview, and when the preview item gives no step. Only the tests read it.
    internal int PreviewContext => Current.Contexts.PreviewContext;

    // The target of the last step of the preview context, or -1 when the preview context is 0.
    public int PreviewTarget => Current.Contexts.PreviewTarget;

    // The outputs that have a final context, from the lowest. Empty when this engine does not draw the preview.
    public IReadOnlyList<int> FinalOutputs => Current.Contexts.FinalOutputs;

    // The target of the last step of the final context of the output, or -1 when the output has no final context.
    public int GetFinalOutputTarget(int output) => Current.Contexts.FinalTargetOf(output);

    // The steps of one context, in render order. A number that is no context gives none.
    public IReadOnlyList<RenderStep> GetSteps(int output) => Current.StepsOf(output);

    // The pictures on the venue mesh, back first.
    public IReadOnlyList<RenderOutputPicture> OutputPictures => Current.Pictures;

    // The count of the targets that the steps of all the outputs write. Only the tests read it.
    internal int TargetCount => Current.TargetCount;

    // The keys of the engine filter objects that the render list needs, one per filter of each Filter step.
    public IReadOnlyList<string> FilterKeys => Current.FilterKeys;

    // The render list as text, with the names of the items. For the debug view of the engine.
    public string StepsText => RenderStepText.Of(this, repository);

    // The composable of a hidden group: visible, Normal, full opacity, no mask. It is in no list of the project.
    public Composition HiddenGroup => preview.HiddenGroup;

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

    private RenderList Build()
    {
        var list = new RenderList();
        stacks.AddRootStack(list);

        if (DrawsPreview)
        {
            preview.AddPreview(list);
            preview.AddFinalOutputs(list);
        }

        return list;
    }
}
