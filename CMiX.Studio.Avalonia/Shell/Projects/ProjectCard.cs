// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// One project of the start page. The path gives the name and the folder, the read of the file gives the rest.
public sealed partial class ProjectCard : ObservableObject
{
    [ObservableProperty]
    private DateTime? savedAt;

    [ObservableProperty]
    private byte[]? picture;

    [ObservableProperty]
    private bool isMissing;

    [ObservableProperty]
    private bool isPinned;

    public ProjectCard(string path)
    {
        Path = path;
    }

    public string Path { get; }

    public string Name => System.IO.Path.GetFileNameWithoutExtension(Path);

    public string Folder => System.IO.Path.GetDirectoryName(Path) ?? string.Empty;

    // Null: the file is not there.
    public void Update(ProjectCardFile? file)
    {
        IsMissing = file is null;
        SavedAt = file?.SavedAt;
        // The same picture keeps its array, so the view does not decode it again.
        if (!IsSamePicture(file?.Picture))
            Picture = file?.Picture;
    }

    private bool IsSamePicture(byte[]? other) =>
        Picture is not null && other is not null && Picture.AsSpan().SequenceEqual(other);
}
