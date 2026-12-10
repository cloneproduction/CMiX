// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.CompilerServices;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Sources;

namespace CMiX.Core.Processors
{
    // Gives the lists that the render stage draws. A list of items is built again only after the list or a visibility changed.
    public class RenderListProcessor
    {
        private readonly Project project;
        private readonly VisibleItemsProcessor items;
        private readonly ControlRepository repository;
        private readonly VisibilityProcessor visibility;
        private readonly ConditionalWeakTable<Layer, LayerItems> layerItems = new();

        // The engine asks for the textures each frame, so one set serves every call.
        private readonly HashSet<CollectionManager> filterInputs = new();
        private readonly HashSet<ITextureSource> shownTextures = new();

        public RenderListProcessor(Project project, VisibleItemsProcessor items, ControlRepository repository, VisibilityProcessor visibility)
        {
            this.project = project;
            this.items = items;
            this.repository = repository;
            this.visibility = visibility;
        }

        // The visible compositions of the project, in the order of the list.
        public IReadOnlyList<Guid> CompositionIds => items.GetVisibleIds(project.CompositionManager);

        public Guid ProjectId => project.ID;

        // An empty ID when no composition is selected.
        public Guid SelectedCompositionId => project.CompositionManager.SelectedItem?.ID ?? Guid.Empty;

        // What one layer draws: its visible entities, then its lights.
        public IReadOnlyList<Guid> GetItemIds(Layer layer)
        {
            if (layer == null)
                return Array.Empty<Guid>();

            return layerItems
                .GetValue(layer, _ => new LayerItems())
                .Get(items.GetVisibleIds(layer.ModelEntityManager), items.GetVisibleIds(layer.LightManager));
        }

        // The visible cameras of one layer. A camera is rendered apart from the items.
        public IReadOnlyList<Guid> GetCameraIds(Layer layer) =>
            layer == null ? Array.Empty<Guid>() : items.GetVisibleIds(layer.CameraManager);

        public IReadOnlyList<Guid> GetVisibleIds(PrefabManager manager) => items.GetVisibleIds(manager);

        // The visible texture sources of one composition, in the order of the repository.
        public IReadOnlyList<Guid> GetTextureSourceIds(Guid compositionId)
        {
            FindFilterInputs();
            FindShownTextures(compositionId);

            var ids = new List<Guid>(shownTextures.Count);
            foreach (var texture in repository.Textures)
                if (shownTextures.Contains(texture) && !visibility.IsHidden(texture.ID))
                    ids.Add(texture.ID);

            return ids;
        }

        // The lists of the textures that the filters of a texture read. The texture can be in many compositions, so the composition of these lists is not known.
        private void FindFilterInputs()
        {
            filterInputs.Clear();
            foreach (var texture in repository.Textures)
                foreach (var filter in TextureSourceFilters.Of(texture))
                    foreach (var input in filter.TextureSelectors)
                        filterInputs.Add(input.Collection);
        }

        // The textures in a visible list of the composition, and the textures that their filters read.
        private void FindShownTextures(Guid compositionId)
        {
            shownTextures.Clear();
            foreach (var texture in repository.Textures)
                if (IsInAListOf(texture, compositionId))
                    AddWithFilterInputs(texture);
        }

        private bool IsInAListOf(ITextureSource texture, Guid compositionId)
        {
            foreach (var list in repository.ListsOf(texture))
                if (list.CompositionID == compositionId && list.Hidden?.Value != true && !filterInputs.Contains(list))
                    return true;

            return false;
        }

        private void AddWithFilterInputs(ITextureSource texture)
        {
            if (!shownTextures.Add(texture))
                return;

            foreach (var filter in TextureSourceFilters.Of(texture))
                foreach (var input in filter.TextureSelectors)
                    if (!input.Hidden.Value)
                        foreach (var read in input.ManagerData.Items.OfType<ITextureSource>())
                            AddWithFilterInputs(read);
        }

        private sealed class LayerItems
        {
            private IReadOnlyList<Guid> entities;
            private IReadOnlyList<Guid> lights;
            private Guid[] ids = Array.Empty<Guid>();

            public IReadOnlyList<Guid> Get(IReadOnlyList<Guid> entities, IReadOnlyList<Guid> lights)
            {
                if (!ReferenceEquals(this.entities, entities) || !ReferenceEquals(this.lights, lights))
                {
                    ids = entities.Concat(lights).ToArray();
                    this.entities = entities;
                    this.lights = lights;
                }

                return ids;
            }
        }
    }
}
