// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using System.Reflection;
using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Tests.Support
{
    // Finds everything of a project that has a live ID: the values, the buttons, the lists, and the items of the lists.
    // An object that two paths reach is in the result once. Two projects with the same items give the same paths.
    internal sealed class ProjectWalker
    {
        // These properties point to an object that another object owns, or that is not a part of the project.
        private static readonly HashSet<string> References = new(StringComparer.Ordinal)
        {
            "Asset", "AssetRepository", "BoundModulator", "Collection", "ControlRepository", "Outputs", "Project",
            "Registry", "SelectedAddress", "SelectedCurve", "SelectedItem", "SelectedOutputMapping", "UndoManager",
        };

        private readonly SortedDictionary<string, object> _found = new(StringComparer.Ordinal);
        private readonly HashSet<object> _seen = new(ReferenceEqualityComparer.Instance);

        private ProjectWalker() { }

        // Gives each object with a live ID by its path.
        public static IReadOnlyDictionary<string, object> Collect(Project project)
        {
            var walker = new ProjectWalker();
            walker.Found("Project", project);
            walker.WalkProperties("Project", project);
            return walker._found;
        }

        public static IReadOnlyDictionary<string, Guid> CollectIds(Project project) =>
            Collect(project).ToDictionary(entry => entry.Key, entry => IdOf(entry.Value));

        public static IReadOnlyDictionary<string, WalkedValue> CollectValues(Project project) =>
            Collect(project).Where(entry => IsValue(entry.Value.GetType()))
                .ToDictionary(entry => entry.Key, entry => new WalkedValue(entry.Value));

        public static IReadOnlyDictionary<string, CMiXButton> CollectButtons(Project project) =>
            Collect(project).Where(entry => entry.Value is CMiXButton)
                .ToDictionary(entry => entry.Key, entry => (CMiXButton)entry.Value);

        private static Guid IdOf(object found) => found is ManagerData list ? list.ID : ((IControl)found).ID;

        // A color and a Redis address derive from GenericValue.
        private static bool IsValue(Type type)
        {
            for (var t = type; t is not null; t = t.BaseType)
            {
                if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(GenericValue<>))
                    return true;
            }

            return false;
        }

        private void Found(string path, object found)
        {
            _seen.Add(found);
            _found[path] = found;
        }

        private void Walk(string path, object o)
        {
            if (o is null || o is string || o.GetType().IsValueType || _seen.Contains(o))
                return;

            if (o is ManagerData list)
            {
                Found(path, list);
                for (var i = 0; i < list.Items.Count; i++)
                    WalkItem($"{path}[{i} {list.Items[i].GetType().Name}]", list.Items[i]);
                return;
            }

            // The ID of a manager is the ID of its list.
            if (o is ReceivableControl and not PrefabManager)
                Found(path, o);

            _seen.Add(o);
            if (o is IEnumerable parts)
            {
                WalkParts(path, parts);
                return;
            }

            WalkProperties(path, o);
        }

        // An item that a second list shares is in the result once.
        private void WalkItem(string path, IControl item)
        {
            if (_seen.Contains(item))
                return;

            Found(path, item);
            WalkProperties(path, item);
        }

        private void WalkParts(string path, IEnumerable parts)
        {
            var i = 0;
            foreach (var part in parts)
                Walk($"{path}[{i++}]", part);
        }

        private void WalkProperties(string path, object o)
        {
            var type = o.GetType();
            if (type.Namespace is null || !type.Namespace.StartsWith("CMiX.Core", StringComparison.Ordinal) || IsValue(type) && o is not IPrefab)
                return;

            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance).OrderBy(p => p.Name, StringComparer.Ordinal))
            {
                if (property.GetIndexParameters().Length > 0 || References.Contains(property.Name))
                    continue;

                // Only the project owns the master beat.
                if (property.Name == nameof(Project.MasterBeat) && o is not Project)
                    continue;

                Walk($"{path}.{property.Name}", property.GetValue(o));
            }
        }
    }
}
