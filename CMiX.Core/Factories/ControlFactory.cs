// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Core.BaseControls;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Presets;
using CMiX.Core.Texturing;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Core.Factories
{
    public class ControlFactory
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ControlRegistry _registry;
        private readonly ControlRepository _controlRepository;
        private readonly FactoryPresets _factoryPresets;

        public ControlFactory(
            ControlRegistry registry,
            ControlRepository controlRepository,
            FactoryPresets factoryPresets,
            IServiceProvider services)
        {
            _serviceProvider = services;
            _registry = registry;
            _controlRepository = controlRepository;
            _factoryPresets = factoryPresets;
            _tracker = new CollectionTracker<IPrefab>(controlRepository.Controls, Track, Untrack);
            _tracker.Start();
        }

        private readonly CollectionTracker<IPrefab> _tracker;

        // The names of the prefabs in the repository. A removal or a rename marks them stale, and the next Create rebuilds them.
        private readonly HashSet<string> _names = new();
        private bool _namesAreStale;
        private bool _applyingName;

        private void Track(IPrefab prefab)
        {
            prefab.Name.PropertyChanged += OnTrackedNameChanged;
            var name = prefab.Name.Value;
            if (name is not null)
                _names.Add(name);
        }

        private void Untrack(IPrefab prefab)
        {
            prefab.Name.PropertyChanged -= OnTrackedNameChanged;
            _namesAreStale = true;
        }

        private void OnTrackedNameChanged(object sender, PropertyChangedEventArgs e)
        {
            if (_applyingName)
                return;
            if (e.PropertyName == nameof(GenericValue<string>.Value))
                _namesAreStale = true;
        }

        private void RebuildNames()
        {
            _names.Clear();
            foreach (var control in _controlRepository.Controls)
            {
                if (control is not IPrefab prefab)
                    continue;
                var name = prefab.Name.Value;
                if (name is not null)
                    _names.Add(name);
            }
            _namesAreStale = false;
        }

        // The first free name of the form "Base.001" for a name that is already used, as in Blender.
        // A number the name already ends with is dropped first: "Layer.001" gives "Layer.002".
        public string UniqueName(string name)
        {
            var baseName = System.Text.RegularExpressions.Regex.Replace(name ?? string.Empty, @"\.\d{3,}$", "");
            if (_namesAreStale)
                RebuildNames();
            return UniqueNameRules.FirstFree(baseName, _names.Contains);
        }

        public IControl Create(Type viewModelType)
        {
            if (viewModelType is null)
                throw new ArgumentNullException(nameof(viewModelType));
            var modelTypeName = viewModelType.FullName + "Model";
            var modelType = viewModelType.Assembly.GetType(modelTypeName)
                            ?? throw new InvalidOperationException($"No model type found for {viewModelType.Name}");
            var controlModel = (IControlModel)Activator.CreateInstance(modelType)!;

            // A new shader shows its first factory preset, which holds the defaults of its model.
            if (controlModel is TextureShaderModel shaderModel)
                shaderModel.PresetName = _factoryPresets.For(modelType)[0].Name;

            return Create(controlModel);
        }

        public IControl Create(IControlModel model)
        {
            var first = _registry.PendingCount;
            IControl control = null;
            _depth++;
            try
            {
                control = CreateControlInstance(model);

                // The default model gives each new value the default that Reset restores.
                var defaults = CreateDefaultModel(model.GetType());
                if (defaults is not null)
                {
                    control.FromModel(defaults);
                    SetNewDefaults(first);
                }

                control.FromModel(model);
                ItemIds.Assign(control);

                // A model with a name comes from a load or a duplicate. Its name is user data and stays.
                if (TryGetStoredName(control, out var storedName))
                    _names.Add(storedName);
                else
                    NameControl(control);
            }
            catch
            {
                (control as Item)?.Release();
                throw;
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
            modelType.GetConstructor(Type.EmptyTypes) is not null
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
            storedName = control is IPrefab prefab ? prefab.Name.Value : null;
            return !string.IsNullOrEmpty(storedName);
        }

        private IControl CreateControlInstance(IControlModel model)
        {
            var modelType = model.GetType();
            var viewModelTypeName = modelType.FullName!.Replace("Model", "");
            var viewModelType = modelType.Assembly.GetType(viewModelTypeName)
                ?? throw new NotSupportedException($"No control type found for {modelType.Name}");
            var scope = _serviceProvider.CreateScope();
            try
            {
                var services = scope.ServiceProvider;
                var control = (IControl)services.GetRequiredService(viewModelType);
                if (control is Item item)
                {
                    item.TakeScope(scope);
                    item.TakeValues(
                        services.GetRequiredService<GenericValue<string>>(),
                        services.GetRequiredService<GenericValue<bool>>(),
                        services.GetRequiredService<GenericValue<bool>>());
                }
                return control;
            }
            catch
            {
                scope.Dispose();
                throw;
            }
        }

        private void NameControl(IControl control)
        {
            if (control is not IPrefab prefab)
                return;

            var label = TypeDisplayName.LabelOf(control.GetType());
            var typeName = label is not null ? label + " Modifier" : TypeDisplayName.Of(control.GetType());

            _applyingName = true;

            // A throwing name setter must not leave the factory permanently blind to renames,
            // so the flag is restored even on the failure path.
            try
            {
                if (control is IModifier)
                {
                    prefab.Name.Value = typeName;
                }
                else
                {
                    if (_namesAreStale)
                        RebuildNames();

                    // The search restarts at the bare type name on every call so a name freed by a
                    // deletion is reused exactly as it was before the set was cached.
                    var newName = typeName;
                    if (_names.Contains(typeName))
                        newName = UniqueNameRules.FirstFree(typeName, _names.Contains);

                    prefab.Name.Value = newName;
                }
            }
            finally
            {
                _applyingName = false;
            }
        }
    }
}
