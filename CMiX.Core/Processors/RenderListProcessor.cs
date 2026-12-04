// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.CompilerServices;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Processors
{
    // Gives the lists that the render stage draws. A list is built again only after the list or a visibility changed.
    public class RenderListProcessor
    {
        private readonly Project project;
        private readonly VisibleItemsProcessor items;
        private readonly ControlRepository repository;
        private readonly VisibilityProcessor visibility;
        private readonly ConditionalWeakTable<Layer, LayerItems> layerItems = new();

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
        public IReadOnlyList<Guid> GetTextureSourceIds(Guid compositionId) =>
            repository.Textures
                .OfType<IHasCompositionID>()
                .Where(source => source.CompositionID == compositionId && !visibility.IsHidden(((IControl)source).ID) && !IsInHiddenList((IControl)source))
                .Select(source => ((IControl)source).ID)
                .ToArray();

        // True when every list that holds the control is hidden. A control in no list is not in a hidden list.
        private bool IsInHiddenList(IControl control)
        {
            var lists = repository.GetCollectionManagers(control);
            return lists.Count > 0 && lists.All(list => list.Hidden?.Value == true);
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
