// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Core.BaseControls;
using CMiX.Core.Modifiers;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Core.Prefabs
{
    public class ControlFactory
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ControlRegistry _registry;
        private readonly ControlRepository _controlRepository;

        public ControlFactory(
            ControlRegistry registry,
            ControlRepository controlRepository,
            IServiceProvider services)
        {
            _serviceProvider = services;
            _registry = registry;
            _controlRepository = controlRepository;
            _tracker = new CollectionTracker<IPrefab>(controlRepository.Controls, Track, Untrack);
            _tracker.Start();
        }

        private readonly CollectionTracker<IPrefab> _tracker;

        // Names of the prefabs currently in the repository, kept so Create does not rebuild the
        // whole set on every call. Adds fill it directly; anything that could invalidate an entry,
        // a removal or a rename through the editable text box, only marks it stale so the next
        // Create rebuilds once. Correctness therefore never depends on tracking a rename precisely.
        private readonly HashSet<string> _names = new();
        private bool _namesAreStale;
        private bool _applyingName;

        private void Track(IPrefab prefab)
        {
            prefab.PrefabService.Name.PropertyChanged += OnTrackedNameChanged;
            var name = prefab.PrefabService.Name.Value;
            if (name != null) _names.Add(name);
        }

        private void Untrack(IPrefab prefab)
        {
            prefab.PrefabService.Name.PropertyChanged -= OnTrackedNameChanged;
            _namesAreStale = true;
        }

        private void OnTrackedNameChanged(object sender, PropertyChangedEventArgs e)
        {
            if (_applyingName) return;
            if (e.PropertyName == nameof(GenericValue<string>.Value))
                _namesAreStale = true;
        }

        private void RebuildNames()
        {
            _names.Clear();
            foreach (var control in _controlRepository.Controls)
            {
                if (control is not IPrefab prefab) continue;
                var name = prefab.PrefabService.Name.Value;
                if (name != null) _names.Add(name);
            }
            _namesAreStale = false;
        }

        // The first free name of the form "Base.001" for a name that is already used, as in Blender.
        // A number the name already ends with is dropped first: "Layer.001" gives "Layer.002".
        public string UniqueName(string name)
        {
            var baseName = System.Text.RegularExpressions.Regex.Replace(name ?? string.Empty, @"\.\d{3,}$", "");
            if (_namesAreStale) RebuildNames();
            return UniqueNameRules.FirstFree(baseName, _names.Contains);
        }

        public IControl Create(Type viewModelType)
        {
            if (viewModelType == null) throw new ArgumentNullException(nameof(viewModelType));
            var modelTypeName = viewModelType.FullName + "Model";
            var modelType = viewModelType.Assembly.GetType(modelTypeName)
                            ?? throw new InvalidOperationException($"No model type found for {viewModelType.Name}");
            var controlModel = (IControlModel)Activator.CreateInstance(modelType)!;
            return Create(controlModel);
        }

        public IControl Create(IControlModel model)
        {
            var first = _registry.PendingCount;
            IControl control;
            _depth++;
            try
            {
                control = CreateControlInstance(model);

                // The default model gives each new value the default that Reset restores.
                var defaults = CreateDefaultModel(model.GetType());
                if (defaults != null)
                {
                    control.FromModel(defaults);
                    SetNewDefaults(first);
                }

                control.FromModel(model);

                // A model that already carries a name comes from a load or a duplicate, where the name
                // is user data and naming would overwrite it. Create(Type) builds a default model whose
                // name is empty, so the new item path still gets an auto generated name.
                if (TryGetStoredName(control, out var storedName))
                    _names.Add(storedName);
                else
                    NameControl(control);
            }
            finally
            {
                _depth--;
            }

            // A nested Create activates only its own controls. The outer Create keeps its pending controls.
            if (_depth == 0)
                _registry.ActivateAll();
            else
                _registry.ActivateFrom(first);
            return control;
        }

        // The number of Create calls that run now. It is more than 1 when a Create runs inside another.
        private int _depth;

        private static IControlModel CreateDefaultModel(Type modelType) =>
            modelType.GetConstructor(Type.EmptyTypes) != null
                ? (IControlModel)Activator.CreateInstance(modelType)
                : null;

        // Only the values built since "first" belong to this control. Outer controls keep their own.
        private void SetNewDefaults(int first)
        {
            var pending = _registry.Pending;
            for (var i = first; i < pending.Count; i++)
                pending[i].SetDefaults();
        }

        private static bool TryGetStoredName(IControl control, out string storedName)
        {
            storedName = control is IPrefab prefab ? prefab.PrefabService.Name.Value : null;
            return !string.IsNullOrEmpty(storedName);
        }

        private IControl CreateControlInstance(IControlModel model)
        {
            var modelType = model.GetType();
            var viewModelTypeName = modelType.FullName!.Replace("Model", "");
            var viewModelType = modelType.Assembly.GetType(viewModelTypeName)
                ?? throw new NotSupportedException($"No control type found for {modelType.Name}");
            return (IControl)_serviceProvider.GetRequiredService(viewModelType);
        }

        private void NameControl(IControl control)
        {
            if (control is not IPrefab prefab) return;

            var label = StringHelper.LabelOf(control.GetType());
            var typeName = label != null ? label + " Modifier" : StringHelper.PascalCaseToDisplay(control.GetType().Name);

            using var suppression = prefab.PrefabService.Name.SuppressSending();
            _applyingName = true;

            // A throwing name setter must not leave the factory permanently blind to renames,
            // so the flag is restored even on the failure path.
            try
            {
                if (control is IModifier)
                {
                    prefab.PrefabService.Name.Value = typeName;
                }
                else
                {
                    if (_namesAreStale) RebuildNames();

                    // The search restarts at the bare type name on every call so a name freed by a
                    // deletion is reused exactly as it was before the set was cached.
                    var newName = typeName;
                    if (_names.Contains(typeName))
                        newName = UniqueNameRules.FirstFree(typeName, _names.Contains);

                    prefab.PrefabService.Name.Value = newName;
                }
            }
            finally
            {
                _applyingName = false;
            }
        }

        public static class StringHelper
        {
            // The ModifierLabel of a type, or null when it has none.
            public static string LabelOf(Type type) =>
                System.Reflection.CustomAttributeExtensions.GetCustomAttribute<ModifierLabelAttribute>(type)?.Label;

            public static string PascalCaseToDisplay(string name) =>
                System.Text.RegularExpressions.Regex.Replace(
                    System.Text.RegularExpressions.Regex.Replace(name, @"(\P{Ll})(\P{Ll}\p{Ll})", "$1 $2"),
                    @"(\p{Ll})(\P{Ll})", "$1 $2");
        }
    }
}
