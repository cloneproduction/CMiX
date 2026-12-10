// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Persistence
{
    // One property of a control and the property of its model with the same name.
    internal sealed record MappedProperty(PropertyInfo Control, PropertyInfo Model)
    {
        public string Name => Model.Name;
        public bool IsList { get; } = Model.PropertyType == typeof(PrefabManagerModel);

        // A part saves and loads itself. Another property is copied.
        public bool IsPart { get; } = typeof(IControlModel).IsAssignableFrom(Model.PropertyType);
    }
}
