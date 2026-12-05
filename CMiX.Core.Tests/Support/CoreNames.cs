// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Tests.Support
{
    // Tells if a name that a patch holds is a type, a member of a type or a namespace of the CMiX.Core assembly.
    // A patch writes a nested type with a dot and a generic type without its arity.
    internal static class CoreNames
    {
        private static readonly HashSet<string> TypeNames = CollectTypeNames();

        private static readonly HashSet<string> NamespaceNames = CollectNamespaceNames();

        public static bool Resolves(string name)
        {
            if (TypeNames.Contains(name) || NamespaceNames.Contains(name))
                return true;

            var lastDot = name.LastIndexOf('.');
            return lastDot > 0 && TypeNames.Contains(name.Substring(0, lastDot));
        }

        private static IEnumerable<Type> CoreTypes() => typeof(IControl).Assembly.GetTypes();

        private static HashSet<string> CollectTypeNames()
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var type in CoreTypes())
            {
                if (type.FullName == null)
                    continue;

                var name = type.FullName.Replace('+', '.');
                names.Add(name);
                names.Add(WithoutArity(name));
            }

            return names;
        }

        private static HashSet<string> CollectNamespaceNames()
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var type in CoreTypes())
            {
                if (type.Namespace != null)
                    names.Add(type.Namespace);
            }

            return names;
        }

        private static string WithoutArity(string name)
        {
            var tick = name.IndexOf('`');
            if (tick < 0)
                return name;

            return name.Substring(0, tick);
        }
    }
}
