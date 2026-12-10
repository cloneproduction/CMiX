// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Modulation
{
    public abstract partial class Modifier : Item, IModifier, IModulatable, IDisposable
    {
        protected Modifier(ModulatorHost modulators, ControlRepository controlRepository, IEnumerable<IModulatorBindable> nestedBindables)
        {
            Modulators = modulators;
            ControlRepository = controlRepository;
            Modulators.Add(nestedBindables);
        }

        public void Dispose() => Modulators.Dispose();

        public ModulatorHost Modulators { get; }
        public PrefabManager ModulatorManager => Modulators.Manager;
        public ControlRepository ControlRepository { get; set; }

        [ObservableProperty]
        private bool isExpanded = true;

        public List<ModulatableValue<float>> Bindables { get; set; } = new();

        public override void FromModel(IControlModel model)
        {
            // The subclass makes its own bindables after the base constructor runs.
            Modulators.Add(Bindables);
            base.FromModel(model);
        }
    }
}
