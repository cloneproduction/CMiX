// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Shell.Projects;

// Why the list of the start page is empty, in English.
public static class ProjectChoiceText
{
    public const string NothingRecent = "No project was opened on this PC yet";
    public const string NoFolder = "No projects folder. Choose one in Preferences.";
    public const string EmptyFolder = "No project in this folder";
    public const string NoMatch = "No match";

    // The total counts the projects of the list, and found counts the ones that the search leaves.
    // Null: the list has a project, or the folder is not read yet.
    public static string? Of(ProjectSource source, ProjectsFolder folder, int total, int found)
    {
        if (found > 0)
            return null;
        if (source == ProjectSource.Folder && folder is { IsChosen: true, IsReading: true, Items.Count: 0 })
            return null;
        if (total > 0)
            return NoMatch;
        if (source == ProjectSource.Recent)
            return NothingRecent;
        if (!folder.IsChosen)
            return NoFolder;

        return EmptyFolder;
    }
}
