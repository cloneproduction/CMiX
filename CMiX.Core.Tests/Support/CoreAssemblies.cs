// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Foundation;

namespace CMiX.Core.Tests.Support;

// The types of CMiX.Core and of CMiX.Foundation, the base of Core.
internal static class CoreAssemblies
{
    public static IEnumerable<Type> Types() =>
        typeof(IControl).Assembly.GetTypes().Concat(typeof(Project).Assembly.GetTypes());

    // True when the type is in the namespace of CMiX.Core or of CMiX.Foundation.
    public static bool HasCoreNamespace(Type type) =>
        type.Namespace is not null
        && (type.Namespace.StartsWith("CMiX.Core", StringComparison.Ordinal) || type.Namespace.StartsWith("CMiX.Foundation", StringComparison.Ordinal));

    // The type with this full name in CMiX.Core or in CMiX.Foundation, else null.
    public static Type Find(string fullName) =>
        typeof(IControl).Assembly.GetType(fullName) ?? typeof(Project).Assembly.GetType(fullName);
}
