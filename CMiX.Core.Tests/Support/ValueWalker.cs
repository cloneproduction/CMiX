using System.Collections;
using System.Reflection;
using CMiX.Core.BaseControls;

namespace CMiX.Core.Tests.Support
{
    // Finds every GenericValue in a control, including those inside ModulatableValue, and the nested controls.
    internal static class ValueWalker
    {
        private static readonly string[] SkippedSuffixes = { "Manager", "Repository", "Messenger", "Factory", "Handler", "Data" };

        public static SortedDictionary<string, WalkedValue> Collect(object root)
        {
            var found = new SortedDictionary<string, WalkedValue>(StringComparer.Ordinal);
            var labels = new SortedDictionary<string, string>(StringComparer.Ordinal);
            Walk(root, root.GetType().Name, new HashSet<object>(ReferenceEqualityComparer.Instance), 0, found, labels);
            return found;
        }

        // The label of every ModulatableValue in a control, by path.
        public static SortedDictionary<string, string> CollectLabels(object root)
        {
            var found = new SortedDictionary<string, WalkedValue>(StringComparer.Ordinal);
            var labels = new SortedDictionary<string, string>(StringComparer.Ordinal);
            Walk(root, root.GetType().Name, new HashSet<object>(ReferenceEqualityComparer.Instance), 0, found, labels);
            return labels;
        }

        private static void Walk(object o, string path, HashSet<object> seen, int depth,
                                 SortedDictionary<string, WalkedValue> found, SortedDictionary<string, string> labels)
        {
            if (o is null || depth > 7 || !seen.Add(o))
                return;
            var t = o.GetType();

            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(GenericValue<>))
            {
                found[path] = new WalkedValue(o);
                return;
            }

            if (t.IsGenericType && t.GetGenericTypeDefinition().Name.StartsWith("ModulatableValue"))
            {
                labels[path] = (string)t.GetProperty("Label")!.GetValue(o);
                Walk(t.GetProperty("ValueSource")!.GetValue(o), path + ".Value", seen, depth + 1, found, labels);
                Walk(t.GetProperty("ModulatorIDSource")!.GetValue(o), path + ".ModulatorID", seen, depth + 1, found, labels);
                Walk(t.GetProperty("BoundOutputNameSource")!.GetValue(o), path + ".BoundOutputName", seen, depth + 1, found, labels);
                return;
            }

            if (o is IEnumerable enumerable && o is not string)
            {
                var i = 0;
                foreach (var item in enumerable)
                    Walk(item, $"{path}[{i++}]", seen, depth + 1, found, labels);
                return;
            }

            if (t.Namespace is null || !t.Namespace.StartsWith("CMiX.Core"))
                return;
            if (SkippedSuffixes.Any(s => t.Name.EndsWith(s)))
                return;

            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (p.GetIndexParameters().Length > 0 || !p.CanRead)
                    continue;
                if (p.Name is "ControlRepository" or "UndoManager" or "ControlMessenger")
                    continue;
                // A control points to these objects of the project, but does not own their values.
                if (p.Name is "Project" or "MasterBeat" or "SelectedOutputMapping" or "SelectedCurve")
                    continue;
                object value;
                try { value = p.GetValue(o); } catch { continue; }
                if (value is null || value is string || value.GetType().IsPrimitive || value.GetType().IsEnum || value is Guid)
                    continue;
                Walk(value, $"{path}.{p.Name}", seen, depth + 1, found, labels);
            }
        }
    }
}
