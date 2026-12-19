// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Foundation.Persistence;

// Marks the property of a control that loads before the other properties.
[AttributeUsage(AttributeTargets.Property)]
public sealed class LoadsFirstAttribute : Attribute
{
}
