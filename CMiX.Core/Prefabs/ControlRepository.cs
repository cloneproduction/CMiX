// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing.Sources;

namespace CMiX.Core.Prefabs
{
    public class ControlRepository
    {
        private readonly Dictionary<Guid, HashSet<CollectionManager>> _collectionManagers = new();

        // It stays empty. ListsOf gives it for a control in no list.
        private readonly HashSet<CollectionManager> _noLists = new();

        private readonly Dictionary<Guid, IControl> _controlsById = new();

        public ControlRepository()
        {
            Compositions = new FilteredControls<Composition>(Controls);
            Layers = new FilteredControls<Layer>(Controls);
            Textures = new FilteredControls<ITextureSource>(Controls);
            Cameras = new FilteredControls<Camera>(Controls);
            Lights = new FilteredControls<LightEntity>(Controls);
            ColorPalettes = new FilteredControls<ColorPaletteModifier>(Controls);
            Entities = new FilteredControls<Entity>(Controls);
            Texts = new FilteredControls<TextEntity>(Controls);
            ModelEntities = new FilteredControls<IPrefab>(Controls, prefab => prefab is IModelEntity);
        }

        public ObservableCollection<IControl> Controls { get; } = new();
        public FilteredControls<Composition> Compositions { get; }
        public FilteredControls<Layer> Layers { get; }
        public FilteredControls<ITextureSource> Textures { get; }
        public FilteredControls<Entity> Entities { get; }
        public FilteredControls<Camera> Cameras { get; }
        public FilteredControls<LightEntity> Lights { get; }
        public FilteredControls<TextEntity> Texts { get; }
        public FilteredControls<ColorPaletteModifier> ColorPalettes { get; }

        public FilteredControls<IPrefab> ModelEntities { get; }

        // Raised when a control that a list holds enters one more list.
        public event Action ListsChanged;

        public void AddControl(IControl control, CollectionManager collectionManager)
        {
            if (control is null)
                return;

            if (!_collectionManagers.ContainsKey(control.ID))
                _collectionManagers[control.ID] = new HashSet<CollectionManager>();

            var isNewList = _collectionManagers[control.ID].Add(collectionManager);

            if (!_controlsById.ContainsKey(control.ID))
            {
                _controlsById[control.ID] = control;
                Controls.Add(control);
            }
            else if (isNewList)
            {
                ListsChanged?.Invoke();
            }
        }

        // Adds a control that sits in no list, like the project.
        public void AddRoot(IControl control)
        {
            if (control is null || _controlsById.ContainsKey(control.ID))
                return;

            _collectionManagers[control.ID] = new HashSet<CollectionManager>();
            _controlsById[control.ID] = control;
            Controls.Add(control);
        }

        public void RemoveControl(IControl control, CollectionManager collectionManager)
        {
            if (control is null || !_collectionManagers.ContainsKey(control.ID))
                return;

            _collectionManagers[control.ID].Remove(collectionManager);

            if (_collectionManagers[control.ID].Count == 0)
            {
                _collectionManagers.Remove(control.ID);
                if (_controlsById.TryGetValue(control.ID, out var indexed) && ReferenceEquals(indexed, control))
                    _controlsById.Remove(control.ID);
                Controls.Remove(control);
            }
        }

        public IControl GetControl(Guid id)
        {
            return _controlsById.TryGetValue(id, out var control) ? control : null;
        }

        public bool HasCollectionManagers(IControl control)
        {
            if (!_collectionManagers.ContainsKey(control.ID))
                return false;
            return _collectionManagers[control.ID].Count > 0;
        }

        // The live lists that hold the control. Read them at once: use GetCollectionManagers to keep them.
        internal HashSet<CollectionManager> ListsOf(IControl control) =>
            _collectionManagers.TryGetValue(control.ID, out var collectionManagers) ? collectionManagers : _noLists;

        public IReadOnlyList<CollectionManager> GetCollectionManagers(IControl control) =>
            control is not null && _collectionManagers.TryGetValue(control.ID, out var collectionManagers)
                ? collectionManagers.ToList()
                : new List<CollectionManager>();
    }
}
