// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using CMiX.Foundation.Prefabs;

namespace CMiX.Foundation.Persistence;

// Saves a control into its model and loads it back. The properties of the model say what is saved, and the names match them.
public static class ModelMapper
{
    private const string ModelSuffix = "Model";

    // The map of each control type, made on its first use. A control type with no model has null.
    private static readonly ConcurrentDictionary<Type, ModelMap> Maps = new();

    private static ModelMap MapOrNull(Type controlType) => Maps.GetOrAdd(controlType, BuildMap);

    // The model type is in the assembly of the control, with the full name of the control and the suffix Model.
    private static ModelMap BuildMap(Type controlType)
    {
        if (controlType.IsGenericType)
            return null;
        var modelType = controlType.Assembly.GetType(controlType.FullName + ModelSuffix);
        if (modelType is null)
            return null;
        return new ModelMap(controlType, modelType);
    }

    private static ModelMap MapOf(IControl control) =>
        MapOrNull(control.GetType())
            ?? throw new InvalidOperationException($"No model type found for {control.GetType().Name}");

    // The parts that the control and its model share. A control with no model of its own, as a value, has none.
    public static IEnumerable<ControlPart> PartsOf(IControl control)
    {
        var map = MapOrNull(control.GetType());
        if (map is null)
            return [];
        return map.Properties.Where(property => property.IsPart)
            .Select(property => new ControlPart(property.Name, (IControl)property.Control.GetValue(control)));
    }

    public static IControlModel Save(IControl control)
    {
        var map = MapOf(control);
        var model = (IControlModel)Activator.CreateInstance(map.ModelType)!;
        if (model is IItemModel item)
            item.ID = control.ID;

        foreach (var property in map.Properties)
            property.Model.SetValue(model, Saved(property, control));
        return model;
    }

    private static object Saved(MappedProperty property, IControl control)
    {
        var value = property.Control.GetValue(control);
        return property.IsPart ? ((IControl)value).ToModel() : value;
    }

    // Loads a new control: the ID of an item, its values and its lists.
    public static void Load(IControl control, IControlModel model)
    {
        if (model is IItemModel item)
            control.ID = item.ID;

        foreach (var property in MapOf(control).Properties)
            LoadProperty(property, control, property.Model.GetValue(model));
    }

    // Changes the parts of a live control. The ID, the lists and the kept parts stay.
    public static void LoadPartsExcept(IControl control, IControlModel model, IReadOnlyCollection<string> kept)
    {
        foreach (var property in MapOf(control).Properties)
            if (property.IsPart && !property.IsList && !kept.Contains(property.Name))
                LoadProperty(property, control, property.Model.GetValue(model));
    }

    private static void LoadProperty(MappedProperty property, IControl control, object saved)
    {
        if (!property.IsPart)
        {
            property.Control.SetValue(control, saved);
            return;
        }

        // An old file can miss a part. The part keeps its default.
        if (saved is null)
            return;

        switch (property.Control.GetValue(control))
        {
            case ILoadableList list: list.LoadFrom((IControlModel)saved); break;
            case IControl part: part.FromModel((IControlModel)saved); break;
        }
    }
}
