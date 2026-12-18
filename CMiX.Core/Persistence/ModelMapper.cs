// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Persistence
{
    // Saves a control into its model and loads it back. The properties of the model say what is saved, and the names match them.
    public static class ModelMapper
    {
        private const string ModelSuffix = "Model";

        private static readonly Dictionary<Type, ModelMap> Maps = BuildMaps();

        private static Dictionary<Type, ModelMap> BuildMaps()
        {
            var assembly = typeof(ModelMapper).Assembly;
            var maps = new Dictionary<Type, ModelMap>();
            foreach (var type in assembly.GetTypes().Where(t => !t.IsAbstract && !t.IsGenericType && typeof(IControl).IsAssignableFrom(t)))
            {
                var modelType = assembly.GetType(type.FullName + ModelSuffix);
                if (modelType is not null)
                    maps.Add(type, new ModelMap(type, modelType));
            }
            return maps;
        }

        private static ModelMap MapOf(IControl control) =>
            Maps.TryGetValue(control.GetType(), out var map)
                ? map
                : throw new InvalidOperationException($"No model type found for {control.GetType().Name}");

        // The parts that the control and its model share. A control with no model of its own, as a value, has none.
        public static IEnumerable<ControlPart> PartsOf(IControl control) =>
            Maps.TryGetValue(control.GetType(), out var map)
                ? map.Properties.Where(property => property.IsPart)
                    .Select(property => new ControlPart(property.Name, (IControl)property.Control.GetValue(control)))
                : Enumerable.Empty<ControlPart>();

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

        // Changes the settings of a live control. The ID, the lists and the name, with all that belongs to it, stay.
        public static void LoadSettings(IControl control, IControlModel model)
        {
            foreach (var property in MapOf(control).Properties.Where(IsSetting))
                LoadProperty(property, control, property.Model.GetValue(model));
        }

        private static bool IsSetting(MappedProperty property) =>
            property.IsPart && !property.IsList && typeof(IPrefab).GetProperty(property.Name) is null;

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
                case PrefabManager list: list.LoadFrom((PrefabManagerModel)saved); break;
                case IControl part: part.FromModel((IControlModel)saved); break;
            }
        }
    }
}
