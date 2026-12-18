// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Modulation
{
    // Unbinds a value when the output it is bound to is removed from a modulator of the list.
    public sealed class ModulatorOutputWatcher : IDisposable
    {
        private readonly CollectionTracker<IModulator> _tracker;
        private readonly Func<IEnumerable<IModulatorBindable>> _bindables;
        private readonly Dictionary<IModulator, Action<string>> _handlers = new();

        public ModulatorOutputWatcher(PrefabManager manager, Func<IEnumerable<IModulatorBindable>> bindables)
        {
            _bindables = bindables;
            _tracker = new CollectionTracker<IModulator>(manager.ManagerData.Items, Watch, Unwatch);
            _tracker.Start();
        }

        private void Watch(IModulator modulator)
        {
            if (modulator is not RedisModulatorBase source || _handlers.ContainsKey(modulator))
                return;

            Action<string> handler = outputName => Unbind(modulator, outputName);
            _handlers[modulator] = handler;
            source.OutputRemoved += handler;
        }

        private void Unwatch(IModulator modulator)
        {
            if (!_handlers.Remove(modulator, out var handler))
                return;
            ((RedisModulatorBase)modulator).OutputRemoved -= handler;
        }

        private void UnwatchAll()
        {
            foreach (var modulator in _handlers.Keys.ToList())
                Unwatch(modulator);
        }

        private void Unbind(IModulator modulator, string outputName)
        {
            var bound = _bindables()
                .Where(bindable => bindable.ModulatorID == modulator.ID && bindable.BoundOutputName == outputName)
                .ToList();

            foreach (var bindable in bound)
                bindable.SetModulatorCommand.Execute(null);
        }

        public void Dispose()
        {
            _tracker.Dispose();
            UnwatchAll();
        }
    }
}
