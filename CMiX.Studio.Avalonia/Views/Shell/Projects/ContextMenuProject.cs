// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Language;
using CMiX.UI.Menus;

namespace CMiX.Studio.Avalonia.Views.Shell.Projects;

// The menu of a card of the start page. It is built at each opening, so it shows the state of that moment.
public static class ContextMenuProject
{
    private const string MenuKey = "project";

    // The container has the menu: the card of a file that is gone is disabled, and a disabled control gets no right click.
    public static void AttachTo(Control container, PanelStartPage view) =>
        ContextMenuOpener.Attach(container, () => Build(container, view));

    private static ContextMenu? Build(Control container, PanelStartPage view)
    {
        if (view.DataContext is not StartPage page || container.DataContext is not ProjectCard card)
            return null;

        var menu = new ContextMenuTitled(container, MenuKey, () => card.Name);
        menu.Add(Open(page, card));
        menu.Add(TogglePin(page.Projects, card, view));
        menu.Add(ShowInFolder(container, card));
        menu.Add(RemoveFromList(page.Projects, card, view));
        return menu.Build();
    }

    private static MenuAction Open(StartPage page, ProjectCard card) =>
        new("project.open", UiText.Of("Open"), "Folder_Opened", () => page.OpenCardCommand.Execute(card))
            { CanRun = page.OpenCardCommand.CanExecute(card) };

    private static MenuAction TogglePin(ProjectList list, ProjectCard card, PanelStartPage view)
    {
        var label = UiText.Of("Pin");
        if (card.IsPinned)
            label = UiText.Of("Unpin");

        return new MenuAction("project.pin", label, "Pin", () =>
        {
            list.TogglePinCommand.Execute(card);
            view.FocusCard(card);
        });
    }

    private static MenuAction ShowInFolder(Control container, ProjectCard card) =>
        new("project.folder", UiText.Of("Show in Folder"), "Folder", () => _ = OpenFolderAsync(container, card.Folder))
            { CanRun = !card.IsMissing };

    private static MenuAction RemoveFromList(ProjectList list, ProjectCard card, PanelStartPage view) =>
        new("project.remove", UiText.Of("Remove from List"), "Remove", () =>
        {
            list.RemoveFromListCommand.Execute(card);
            view.FocusCard(card);
        }) { CanRun = list.RemoveFromListCommand.CanExecute(card), ReplacesData = true };

    private static Task OpenFolderAsync(Control container, string folder)
    {
        if (TopLevel.GetTopLevel(container) is not { } window || WindowContext.Of(container) is not { } context)
            return Task.CompletedTask;

        return OpenFolderAsync(window.Launcher, context.Log, folder);
    }

    // A drive that does not answer can hold the launcher, so it runs on another thread.
    internal static async Task OpenFolderAsync(ILauncher launcher, Log log, string folder)
    {
        try
        {
            if (!await Task.Run(() => launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(folder))))
                log.ErrorOfAction(UiText.Format("The folder {0} cannot be opened.", folder));
        }
        catch (Exception exception)
        {
            log.ErrorOfAction(UiText.Format("{0}: {1}: {2}", UiText.Of("Show in Folder"), folder, exception.Message));
        }
    }
}
