// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Shell.Settings;

// An entry of the list of folders for the projects. An empty path is no folder.
public sealed record ProjectsFolderChoice(string Name, string Path);
