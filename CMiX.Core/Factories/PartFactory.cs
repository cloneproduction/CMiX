// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Core.Factories
{
    // Makes the parts of one control. Never ask it for a control that the whole project shares.
    public sealed class PartFactory
    {
        private readonly IServiceProvider _services;

        public PartFactory(IServiceProvider services)
        {
            _services = services;
        }

        public GenericValue<T> Value<T>() => Make<GenericValue<T>>();

        public ModulatableValue<T> Modulatable<T>() => Make<ModulatableValue<T>>();

        public T Make<T>() where T : IControl => _services.GetRequiredService<T>();

        public ModulatorHost MakeModulators() => _services.GetRequiredService<ModulatorHost>();
    }
}
