// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Tests.Support;

// An English text that CMiX shows, with its context when it has one. Source is the kind of its place, and Place is the file or the type that holds it.
internal sealed record ShownText(string English, string Source, string Place)
{
    // The text on an English screen: BlendMode|Screen is Screen.
    public string OnScreen => TextTable.English.Of(English);

    public override string ToString() => $"{Source}: {Place}";
}
