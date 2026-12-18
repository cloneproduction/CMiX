// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Persistence
{
    // The properties that a control and its model share, in the order of a load.
    internal sealed class ModelMap
    {
        public ModelMap(Type controlType, Type modelType)
        {
            ModelType = modelType;

            var pairs = modelType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(model => model.Name != nameof(IItemModel.ID))
                .Select(model => new MappedProperty(controlType.GetProperty(model.Name), model))
                .Where(pair => pair.Control is not null);

            // A value finds its modulator during the load, so the modulators load first.
            Properties = pairs.OrderBy(LoadOrder).ToArray();
        }

        public Type ModelType { get; }
        public IReadOnlyList<MappedProperty> Properties { get; }

        private static int LoadOrder(MappedProperty property)
        {
            if (property.Name == nameof(IModulatable.ModulatorManager))
                return 0;
            return property.IsList ? 2 : 1;
        }
    }
}
