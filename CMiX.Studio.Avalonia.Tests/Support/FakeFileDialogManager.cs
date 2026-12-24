// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Views.Shell.Dialogs;
using HanumanInstitute.MvvmDialogs.Avalonia;
using HanumanInstitute.MvvmDialogs.FileSystem;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;

namespace CMiX.Studio.Avalonia.Tests.Support;

// Answers the open and the save file dialog with a fixed path, without a window, and counts the times a dialog was shown.
// A null path is a cancelled dialog.
public sealed class FakeFileDialogManager : MainWindowDialogManager
{
    private readonly string? _path;

    public FakeFileDialogManager(string? path)
        : base(new EmptyViewLocator(), new DialogFactory())
    {
        _path = path;
    }

    public int TimesShown { get; private set; }

    public OpenFileDialogSettings? LastOpenSettings { get; private set; }

    public override Task<object?> ShowFrameworkDialogAsync<TSettings>(INotifyPropertyChanged? ownerViewModel, TSettings settings, Func<object, string>? resultToString = null)
    {
        if (settings is OpenFileDialogSettings openSettings)
        {
            TimesShown++;
            LastOpenSettings = openSettings;
            return Task.FromResult<object?>(ChosenFiles());
        }
        if (settings is SaveFileDialogSettings)
        {
            TimesShown++;
            return Task.FromResult<object?>(ChosenFiles().FirstOrDefault());
        }
        return base.ShowFrameworkDialogAsync(ownerViewModel, settings, resultToString);
    }

    private IReadOnlyList<IDialogStorageFile> ChosenFiles()
    {
        if (_path is null)
            return [];

        return [new DesktopDialogStorageFile(_path)];
    }
}
