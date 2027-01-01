// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;

namespace CMiX.Studio.Avalonia.Shell.Persistence;

// A project file that a search of a folder found, with the time of its last save.
public sealed record FoundProject(string Path, DateTime SavedAt);
