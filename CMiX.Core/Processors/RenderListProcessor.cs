// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Processors
{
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

        // The visible compositions of the project, in the order of the list.
        public IReadOnlyList<Guid> CompositionIds => items.GetVisibleIds(project.CompositionManager);

        public Guid ProjectId => project.ID;

        // An empty ID when no composition is selected.
        public Guid SelectedCompositionId => project.CompositionManager.SelectedItem?.ID ?? Guid.Empty;

        // What one layer draws: its visible entities, then its lights.
        public IReadOnlyList<Guid> GetItemIds(Layer layer) =>
            layer == null
                ? Array.Empty<Guid>()
                : items.GetVisibleIds(layer.ModelEntityManager).Concat(items.GetVisibleIds(layer.LightManager)).ToArray();

        // The visible cameras of one layer. A camera is rendered apart from the items.
        public IReadOnlyList<Guid> GetCameraIds(Layer layer) =>
            layer == null ? Array.Empty<Guid>() : items.GetVisibleIds(layer.CameraManager);

        public IReadOnlyList<Guid> GetVisibleIds(PrefabManager manager) => items.GetVisibleIds(manager);

        public IReadOnlyList<Guid> GetTextureSourceIds(Guid compositionId) => textures.GetTextureSourceIds(compositionId);
    }
}
