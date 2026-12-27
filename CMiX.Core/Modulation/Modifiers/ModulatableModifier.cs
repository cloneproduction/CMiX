// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation.Modifiers;

public abstract class ModulatableModifier : Modifier, IModulatable, IDisposable
{
    protected ModulatableModifier(PartFactory parts)
    {
        Modulators = parts.MakeModulators();
    }

    public void Dispose() => Modulators.Dispose();

    public ModulatorHost Modulators { get; }
    public PrefabManager ModulatorManager => Modulators.Manager;

    public List<ModulatableValue<float>> Bindables { get; set; } = [];

    public override void FromModel(IControlModel model)
    {
        // The subclass makes its own bindables after the base constructor runs.
        Modulators.Add(Bindables);
        base.FromModel(model);
    }
}
