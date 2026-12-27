// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tests.Support;

// An English text that CMiX shows. Source is the kind of its place, and Place is the file or the type that holds it.
internal sealed record ShownText(string English, string Source, string Place)
{
    public override string ToString() => $"{Source}: {Place}";
}
