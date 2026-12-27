// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Engine;

// Gives the lists that the render stage draws.
public class RenderListProcessor
{
    private readonly Project project;
    private readonly VisibleItemsProcessor items;
    private readonly TextureListProcessor textures;

    public RenderListProcessor(Project project, VisibleItemsProcessor items, TextureListProcessor textures)
    {
        this.project = project;
        this.items = items;
        this.textures = textures;
    }

    // The visible compositions of the project that hold only layers, in the order of the list.
    // The patch draws each item of a composition as a layer, so it gets no other composition.
    public IReadOnlyList<Guid> CompositionIds
    {
        get
        {
            var drawable = project.CompositionManager.ManagerData.Items
                .OfType<Composition>()
                .Where(composition => composition.LayerManager.ManagerData.Items.All(item => item is Layer))
                .Select(composition => composition.ID)
                .ToHashSet();
            return items.GetVisibleIds(project.CompositionManager).Where(drawable.Contains).ToArray();
        }
    }

    public Guid ProjectId => project.ID;

    // An empty ID when no composition is selected.
    public Guid SelectedCompositionId => project.CompositionManager.SelectedItem?.ID ?? Guid.Empty;

    // What one layer draws: its visible entities, then its lights.
    public IReadOnlyList<Guid> GetItemIds(Layer layer)
    {
        if (layer is null || IsContentHidden(layer))
            return [];

        return items.GetVisibleIds(layer.ModelEntityManager).Concat(items.GetVisibleIds(layer.LightManager)).ToArray();
    }

    // The visible cameras of one layer. A camera is rendered apart from the items.
    public IReadOnlyList<Guid> GetCameraIds(Layer layer)
    {
        if (layer is null || IsContentHidden(layer))
            return [];

        return items.GetVisibleIds(layer.CameraManager);
    }

    // The Hidden of the entity list hides the whole content of the layer: the entities, the cameras and the lights.
    private static bool IsContentHidden(Layer layer) => layer.ModelEntityManager.Hidden.Value;

    public IReadOnlyList<Guid> GetVisibleIds(PrefabManager manager) => items.GetVisibleIds(manager);

    public IReadOnlyList<Guid> GetTextureSourceIds(Guid compositionId) => textures.GetTextureSourceIds(compositionId);
}
