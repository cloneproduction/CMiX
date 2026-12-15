// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Specialized;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Modulation
{
    // Owns the modulator list of a control. It gives each bindable value a way to find its
    // modulator and unbinds a value when its modulator is removed.
    public sealed class ModulatorHost : IDisposable
    {
        private readonly List<IModulatorBindable> _bindables = new();
        private readonly List<ModulatableValue<float>> _floats = new();
        private readonly List<ModulatableValue<int>> _integers = new();
        private readonly List<ModulatableValue<bool>> _booleans = new();
        private readonly List<IModulatorBindable> _readByOwner = new();

        public ModulatorHost(PrefabManager manager)
        {
            Manager = manager;
            Manager.ManagerData.Items.CollectionChanged += OnItemsChanged;
            _outputWatcher = new ModulatorOutputWatcher(manager, () => _bindables.ToList());
        }

        private readonly ModulatorOutputWatcher _outputWatcher;

        public PrefabManager Manager { get; }

        public IReadOnlyList<IModulatorBindable> Bindables => _bindables;

        // The values that a modulator can move, by type. The engine patch reads them in this order.
        public IReadOnlyList<ModulatableValue<float>> Floats => _floats;
        public IReadOnlyList<ModulatableValue<int>> Integers => _integers;
        public IReadOnlyList<ModulatableValue<bool>> Booleans => _booleans;

        public void Add(params IModulatorBindable[] bindables) => Add((IEnumerable<IModulatorBindable>)bindables);

        public void Add(IEnumerable<IModulatorBindable> bindables)
        {
            foreach (var bindable in bindables)
                if (Bind(bindable)) AddByType(bindable);
        }

        // The values that the engine patch reads from their owner, as the Transform2D and the Blend Opacity of a shader.
        // A modulator can move them, but they stay out of Floats, Integers and Booleans: those follow the shader pins.
        public IReadOnlyList<IModulatorBindable> ReadByOwner => _readByOwner;

        public void AddReadByOwner(IEnumerable<IModulatorBindable> bindables)
        {
            foreach (var bindable in bindables)
                if (Bind(bindable)) _readByOwner.Add(bindable);
        }

        // Skips a bindable that the host holds already.
        private bool Bind(IModulatorBindable bindable)
        {
            if (_bindables.Contains(bindable)) return false;
            bindable.ModulatorLookup = Find;
            _bindables.Add(bindable);
            return true;
        }

        private void AddByType(IModulatorBindable bindable)
        {
            switch (bindable)
            {
                case ModulatableValue<float> value: _floats.Add(value); break;
                case ModulatableValue<int> value: _integers.Add(value); break;
                case ModulatableValue<bool> value: _booleans.Add(value); break;
            }
        }

        private IModulator Find(Guid id) =>
            Manager.ManagerData.Items.OfType<IModulator>().FirstOrDefault(m => m.ID == id);

        private void OnItemsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            // A reorder is a Move that also fills OldItems. Only a real removal unbinds.
            if (e.Action != NotifyCollectionChangedAction.Remove || e.OldItems == null) return;

            foreach (IControl removed in e.OldItems)
                foreach (var bindable in _bindables.Where(b => b.ModulatorID == removed.ID))
                    bindable.SetModulatorCommand.Execute(null);
        }

        public void Dispose()
        {
            Manager.ManagerData.Items.CollectionChanged -= OnItemsChanged;
            _outputWatcher.Dispose();
            Manager.Dispose();
        }
    }
}
