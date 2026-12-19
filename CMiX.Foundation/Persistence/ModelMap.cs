// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using CMiX.Foundation.Prefabs;

namespace CMiX.Foundation.Persistence;

// The properties that a control and its model share, in the order of a load.
internal sealed class ModelMap
{
    public ModelMap(Type controlType, Type modelType)
    {
        ModelType = modelType;

        var pairs = modelType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(model => model.Name != nameof(IItemModel.ID))
            .Where(model => controlType.GetProperty(model.Name) is not null)
            .Select(model => new MappedProperty(controlType.GetProperty(model.Name), model));

        // A value finds its modulator during the load, so the modulators load first.
        Properties = pairs.OrderBy(property => LoadOrder(controlType, property)).ToArray();
    }

    public Type ModelType { get; }
    public IReadOnlyList<MappedProperty> Properties { get; }

    private static int LoadOrder(Type controlType, MappedProperty property)
    {
        if (IsLoadedFirst(controlType, property.Name))
            return 0;
        return property.IsList ? 2 : 1;
    }

    // An attribute on a property of an interface is not on the property of the class, so the interfaces are read too.
    private static bool IsLoadedFirst(Type controlType, string name) =>
        controlType.GetInterfaces().Append(controlType)
            .Select(type => type.GetProperty(name))
            .Any(property => property is not null && property.IsDefined(typeof(LoadsFirstAttribute)));
}
